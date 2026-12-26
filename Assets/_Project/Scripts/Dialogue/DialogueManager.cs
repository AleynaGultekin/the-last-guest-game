using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TheLastGuest.Core;
using TheLastGuest.Evidence;
using TheLastGuest.LLM;
using TheLastGuest.NPC;
using TheLastGuest.UI;

namespace TheLastGuest.Dialogue
{
    // Diyaloğun kurallarını uygular (GDD 4.6, 5.6, 8.2):
    //  - Tek görüşmede en fazla 2 soru, sonra NPC görüşmeyi kapatır; 60 sn veya yeni kanıt sonrası tekrar konuşulur.
    //  - Başarıyla sorulan soru tekrar gösterilmez; kanıt toplandıkça yeni sorular açılır.
    //  - Riskli seçimde başarı şartı yoksa NPC güvenliği çağırır (veya görevli o an yakalar).
    //  - LLM sadece sabit cevabı yeniden ifade eder ve takip sorusu üretir; doğrulamadan geçmezse sabit metin gösterilir.
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        [Header("Referanslar")]
        [SerializeField] private DialogueUI ui;
        [Tooltip("Boş bırakılırsa oyun tamamen sabit cevaplarla çalışır")]
        [SerializeField] private BackendLLMService llmService;

        [Header("Kurallar")]
        [SerializeField] private int maxQuestionsPerTalk = 2;
        [SerializeField] private float cooldownSeconds = 60f;
        [Tooltip("Havuzdan aynı anda en fazla kaç soru gösterilir")]
        [SerializeField] private int maxPoolOptions = 3;
        [Tooltip("LLM'in ürettiği takip sorusu seçenek olarak gösterilsin mi?")]
        [SerializeField] private bool useFollowUps = true;
        [SerializeField] private int historySize = 6;

        [Header("Metinler")]
        [SerializeField] private string endConversationText = "Konuşmayı bitir";
        [SerializeField] private string nothingMoreLine = "Şu an size anlatabileceğim başka bir şey yok.";

        public event Action<string> OnConversationStarted;   // npcId (Sinem: NPC Talk durumuna geçer)
        public event Action<string> OnConversationEnded;     // npcId
        public event Action<string, string> OnNpcLine;       // npcId, emotion (animasyon için)

        public bool IsInConversation => currentNpc != null;
        public string CurrentNpcId => currentNpc != null ? currentNpc.Profile.npcId : null;

        private ConversationHistory history;
        private DialogueNPC currentNpc;
        private int questionsThisTalk;
        private string pendingFollowUp;
        private DialogueQuestion pendingFailure;
        private bool conversationOver;
        private bool endChosenByPlayer;
        private int chosenIndex;
        private string freeQuestion;   // S21: oyuncunun kendi yazdığı soru (yoksa null)

        private ILLMService Llm => llmService;
        private bool LlmReady => llmService != null && Llm.IsAvailable;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            history = new ConversationHistory(historySize);
        }

        // ---------- Başlatma ----------

        // DialogueNPC.Interact çağırır (oyuncu E'ye bastı)
        public void StartConversation(DialogueNPC npc)
        {
            if (!CanStart(npc)) return;
            StartCoroutine(RunConversation(npc, npc.FindActiveEncounter()));
        }

        // Tetik alanı veya NPC AI çağırır (NPC oyuncuya kendisi gelir ve soru sorar)
        public void StartEncounter(DialogueNPC npc, DialogueEncounter encounter)
        {
            if (!CanStart(npc) || encounter == null) return;
            StartCoroutine(RunConversation(npc, encounter));
        }

        private bool CanStart(DialogueNPC npc)
        {
            return npc != null && !IsInConversation && GameManager.Instance.State == GameState.Playing;
        }

        // ---------- Ana akış ----------

        private IEnumerator RunConversation(DialogueNPC npc, DialogueEncounter encounter)
        {
            Begin(npc);

            if (encounter != null)
            {
                yield return Say(encounter.npcLine, "calm");
                yield return RunEncounterChoice(encounter);
            }
            else if (!npc.CanTalk)
            {
                yield return Say(RandomLine(npc.Profile.barks, nothingMoreLine), "calm");
            }
            else if (IsOnCooldown(npc))
            {
                yield return Say(npc.Profile.busyLine, "calm");
            }
            else
            {
                yield return RunQuestionLoop();
            }

            // Oyuncu "Konuşmayı bitir"i kendisi seçmediyse son repliği okuyabilsin diye tek seçenek gösterilir
            if (!endChosenByPlayer)
            {
                yield return Choose(new List<string> { endConversationText });
            }

            End();
        }

        private IEnumerator RunQuestionLoop()
        {
            while (!conversationOver)
            {
                List<DialogueQuestion> pool = DialogueOptionProvider.GetAvailableQuestions(currentNpc, maxPoolOptions);
                bool hasFollowUp = !string.IsNullOrEmpty(pendingFollowUp);

                if (pool.Count == 0 && !hasFollowUp)
                {
                    yield return Say(RandomLine(currentNpc.Profile.barks, nothingMoreLine), "calm");
                    yield break;
                }

                // Seçenekler: havuz soruları + (varsa) LLM takip sorusu + "Konuşmayı bitir"
                List<string> labels = new List<string>();
                foreach (DialogueQuestion q in pool) labels.Add(q.questionText);
                if (hasFollowUp) labels.Add(pendingFollowUp);
                labels.Add(endConversationText);

                yield return ChooseOrType(labels);

                if (freeQuestion == null && chosenIndex == labels.Count - 1)
                {
                    endChosenByPlayer = true;
                    yield break;
                }

                bool askedIntro = false;
                if (freeQuestion != null)
                {
                    yield return AskFollowUp(freeQuestion);   // S21: yazılan soru yapay zekâya gider
                }
                else if (chosenIndex < pool.Count)
                {
                    askedIntro = pool[chosenIndex] == currentNpc.IntroQuestion;
                    yield return AskQuestion(pool[chosenIndex]);
                }
                else
                {
                    yield return AskFollowUp(pendingFollowUp);
                }

                if (conversationOver) yield break;

                if (!askedIntro) questionsThisTalk++;   // "Kimsiniz?" soru sınırına sayılmaz
                if (questionsThisTalk >= maxQuestionsPerTalk)
                {
                    yield return Say(currentNpc.Profile.closingLine, "calm");
                    currentNpc.CooldownEndTime = Time.time + cooldownSeconds;
                    currentNpc.EvidenceCountAtClose = EvidenceCount();
                    yield break;
                }
            }
        }

        // Karşılaşma: NPC sordu, oyuncu bir seçenek seçer, görüşme biter
        private IEnumerator RunEncounterChoice(DialogueEncounter encounter)
        {
            List<DialogueQuestion> options = DialogueOptionProvider.GetEncounterOptions(encounter);
            if (options.Count == 0)
            {
                conversationOver = true;
                yield break;
            }

            List<string> labels = new List<string>();
            foreach (DialogueQuestion q in options) labels.Add(q.questionText);
            yield return Choose(labels);

            DialogueQuestion chosen = options[chosenIndex];
            bool success = chosen.IsSuccessful();
            yield return AskQuestion(chosen);

            if (success && !string.IsNullOrEmpty(encounter.completedFlag))
            {
                StoryFlags.Instance.Set(encounter.completedFlag);
            }
            conversationOver = true;
        }

        // ---------- Soru sorma ----------

        private IEnumerator AskQuestion(DialogueQuestion q)
        {
            NPCProfile profile = currentNpc.Profile;
            bool success = q.IsSuccessful();
            string fixedAnswer = success ? q.answerText : q.failAnswerText;

            string reply = fixedAnswer;
            string emotion = success ? "calm" : "angry";
            string followUp = null;

            // Riskli seçeneğin sonucu her zaman sabit metindir; LLM sadece başarılı ve Rephrase olan cevaplara dokunur
            if (success && q.llmMode == LLMMode.Rephrase && LlmReady)
            {
                LLMResponse response = null;
                LLMRequest request = BuildRequest(profile, PromptBuilder.BuildRephraseMessage(q.questionText, fixedAnswer));
                yield return RequestLlm(request, r => response = r);

                if (LLMReplyValidator.IsValidRephrase(response, fixedAnswer, q.requiredKeywords, profile))
                {
                    reply = response.reply;
                    emotion = response.emotion;
                    followUp = response.followUp;
                }
                else if (response != null)
                {
                    Debug.Log($"[Dialogue] LLM cevabı doğrulamadan geçmedi, sabit metin gösteriliyor: {response.reply}");
                }
            }

            history.Add(profile.npcId, "user", q.questionText);
            history.Add(profile.npcId, "assistant", reply);
            yield return Say(reply, emotion);
            pendingFollowUp = FilterFollowUp(followUp);

            if (!success)
            {
                pendingFailure = q;      // Görüşme kapanınca uygulanır
                conversationOver = true;
                yield break;
            }

            ApplySuccess(q);

            if (q.nextEncounter != null)
            {
                yield return RunEncounterChoice(q.nextEncounter);
            }
        }

        private IEnumerator AskFollowUp(string question)
        {
            NPCProfile profile = currentNpc.Profile;
            pendingFollowUp = null;

            string reply = RandomLine(profile.deflectLines, nothingMoreLine);
            string emotion = "calm";
            string nextFollowUp = null;

            if (LlmReady)
            {
                LLMResponse response = null;
                LLMRequest request = BuildRequest(profile, PromptBuilder.BuildFreeMessage(question));
                yield return RequestLlm(request, r => response = r);

                if (LLMReplyValidator.IsValidFreeReply(response, profile))
                {
                    reply = response.reply;
                    emotion = response.emotion;
                    nextFollowUp = response.followUp;
                }
            }

            history.Add(profile.npcId, "user", question);
            history.Add(profile.npcId, "assistant", reply);
            yield return Say(reply, emotion);
            pendingFollowUp = FilterFollowUp(nextFollowUp);
        }

        private void ApplySuccess(DialogueQuestion q)
        {
            StoryFlags.Instance.Set(StoryFlagIds.Asked(q.questionId));

            if (q.grantsEvidence != null)
            {
                EvidenceManager.Instance.Collect(q.grantsEvidence);
            }
            foreach (string flag in q.setsFlags)
            {
                StoryFlags.Instance.Set(flag);
            }
            if (q.advanceToChapter > 0)
            {
                ChapterManager.Instance.SetChapter(q.advanceToChapter);
            }
        }

        // ---------- Başla / bitir ----------

        private void Begin(DialogueNPC npc)
        {
            currentNpc = npc;
            questionsThisTalk = 0;
            pendingFollowUp = null;
            pendingFailure = null;
            conversationOver = false;
            endChosenByPlayer = false;

            GameManager.Instance.SetState(GameState.Dialogue);
            ui.Open(npc.Profile);
            OnConversationStarted?.Invoke(npc.Profile.npcId);
        }

        private void End()
        {
            DialogueNPC npc = currentNpc;
            DialogueQuestion failure = pendingFailure;

            ui.Close();
            currentNpc = null;
            pendingFailure = null;
            GameManager.Instance.SetState(GameState.Playing);
            OnConversationEnded?.Invoke(npc.Profile.npcId);

            // Yanlış seçimin sonucu görüşme kapandıktan sonra gelir (GDD 8.1: konuk ayrılınca güvenliğe haber verir)
            if (failure != null)
            {
                if (failure.failMode == FailMode.ImmediateCapture)
                    CaptureSystem.Instance.CatchPlayer(failure.failOutcome);
                else
                    CaptureSystem.Instance.RaiseAlarm(npc.transform.position, failure.failOutcome);
            }
        }

        // ---------- Yardımcılar ----------

        private IEnumerator Say(string text, string emotion)
        {
            OnNpcLine?.Invoke(currentNpc.Profile.npcId, emotion);
            yield return ui.TypeLine(text);
        }

        // S21: Seçenekleri gösterir ve altına yazı kutusu ekler. Oyuncu ya bir seçenek seçer ya da kendi sorusunu yazar.
        private IEnumerator ChooseOrType(List<string> labels)
        {
            chosenIndex = -1;
            freeQuestion = null;
            ui.ShowOptions(labels, index => chosenIndex = index);
            ui.ShowFreeInput(text => freeQuestion = text);
            while (chosenIndex < 0 && freeQuestion == null) yield return null;
            ui.ClearOptions();
        }

        private IEnumerator Choose(List<string> labels)
        {
            chosenIndex = -1;
            ui.ShowOptions(labels, index => chosenIndex = index);
            while (chosenIndex < 0) yield return null;
            ui.ClearOptions();
        }

        private IEnumerator RequestLlm(LLMRequest request, Action<LLMResponse> onDone)
        {
            ui.SetLoading(true);
            yield return Llm.RequestReply(request, onDone);
            ui.SetLoading(false);
        }

        private LLMRequest BuildRequest(NPCProfile profile, string message)
        {
            return new LLMRequest
            {
                npcId = profile.npcId,
                systemPrompt = PromptBuilder.BuildSystemPrompt(profile),
                history = history.Get(profile.npcId),
                question = message
            };
        }

        private string FilterFollowUp(string followUp)
        {
            if (!useFollowUps || !LlmReady) return null;

            List<string> existing = new List<string>();
            foreach (DialogueQuestion q in currentNpc.Questions)
            {
                if (q != null) existing.Add(q.questionText);
            }
            return LLMReplyValidator.IsValidFollowUp(followUp, existing, currentNpc.Profile) ? followUp.Trim() : null;
        }

        private bool IsOnCooldown(DialogueNPC npc)
        {
            bool timeLeft = Time.time < npc.CooldownEndTime;
            bool noNewEvidence = EvidenceCount() == npc.EvidenceCountAtClose;
            return timeLeft && noNewEvidence;   // Yeni kanıt bulunduysa beklemeden konuşulabilir
        }

        private static int EvidenceCount()
        {
            return EvidenceManager.Instance != null ? EvidenceManager.Instance.Collected.Count : 0;
        }

        private static string RandomLine(string[] lines, string fallback)
        {
            if (lines == null || lines.Length == 0) return fallback;
            return lines[UnityEngine.Random.Range(0, lines.Length)];
        }
    }
}
