using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TheLastGuest.Core;
using TheLastGuest.Evidence;
using TheLastGuest.UI;

namespace TheLastGuest.Accusation
{
    [Serializable]
    public class ConfrontationLine
    {
        public string speaker;
        [TextArea(2, 4)] public string text;
        public ConfrontationLine() { }
        public ConfrontationLine(string speaker, string text) { this.speaker = speaker; this.text = text; }
    }

    [Serializable]
    public class WrongReply
    {
        public string evidenceId;
        [TextArea(1, 3)] public string reply;
        public WrongReply() { }
        public WrongReply(string id, string reply) { evidenceId = id; this.reply = reply; }
    }

    [Serializable]
    public class Objection
    {
        [TextArea(1, 3)] public string objection;
        public string[] acceptedIds;
        public WrongReply[] wrongReplies;
        [TextArea(1, 3)] public string defaultWrongReply;
        public ConfrontationLine[] afterCorrect;
    }

    // Yüzleşme (GDD 5.4, 5.6): doğru suçlamadan sonra oynar. 3 itirazda oyuncu bir kanıt gösterir.
    // allowedWrong kadar yanlışa izin var; bir fazlası "Murat seni yalancı çıkardı" Game Over'ı.
    // Sonda foundSelimBody varsa Final A, yoksa Final B. Bütün replikler sabittir, LLM kullanılmaz.
    public class ConfrontationController : MonoBehaviour
    {
        public static ConfrontationController Instance { get; private set; }

        [SerializeField] private ConfrontationUI ui;
        [SerializeField] private EndingUI endingUI;
        [SerializeField] private FailOutcome failOutcome;
        [SerializeField] private int allowedWrong = 1;
        [SerializeField] private AudioSource sirenSound;   // İsteğe bağlı

        [SerializeField] private ConfrontationLine[] intro =
        {
            new ConfrontationLine("Murat", "Sanırım bu gece boyunca oldukça fazla soru sordunuz. Bir sonuca ulaştığınızı düşünüyorum."),
        };

        [SerializeField] private Objection[] objections =
        {
            new Objection
            {
                objection = "Vasiyetle ne ilgim olabilir? Ben sadece avukatım.",
                acceptedIds = new[] { "K3", "D1", "K4", "K1" },
                wrongReplies = new[] { new WrongReply("K5", "Bu Baran'ın raporu. Siz de gördünüz, asıl öfkeli olan o.") },
                defaultWrongReply = "Bunun vasiyetle ya da benimle bir ilgisi yok.",
                afterCorrect = new[]
                {
                    new ConfrontationLine("Sen", "Yeni vasiyet vakfı denetime açacaktı. Yıllardır vakıftan aldıklarınız ortaya çıkacaktı."),
                    new ConfrontationLine("Murat", "Ben yalnızca Selim Bey'in yanlış kararlar vermesini engellemeye çalışıyordum."),
                },
            },
            new Objection
            {
                objection = "21:15'ten beri salondaydım, herkes gördü.",
                acceptedIds = new[] { "K2", "D2" },
                wrongReplies = new[] { new WrongReply("D1", "Leyla Hanım'ın vasiyet hakkındaki dedikodusu saatimi değiştirmez.") },
                defaultWrongReply = "Bu, benim nerede olduğumu göstermiyor.",
                afterCorrect = new[]
                {
                    new ConfrontationLine("Sen", "21:15'ten beri salonda olduğunuzu söylediniz. Ama defterde 21:30'da Selim'le randevunuz var. Ayşe, Selim'in sizinle tartıştıktan sonra odaya gittiğini gördü."),
                },
            },
            new Objection
            {
                objection = "Çalışma odasının yakınına bile gitmedim.",
                acceptedIds = new[] { "D3" },
                wrongReplies = new[] { new WrongReply("K6", "1998'deki bir yangın fotoğrafı mı? Ciddi olamazsınız.") },
                defaultWrongReply = "Bu beni o odaya koymaz.",
                afterCorrect = new[]
                {
                    new ConfrontationLine("Sen", "Nermin sizi 21:55'te o odadan çıkarken gördü."),
                    new ConfrontationLine("Murat", "Bu insanların söylediklerine dayanarak beni suçlayamazsınız."),
                    new ConfrontationLine("Sen", "Ben de o kapının önündeydim. Sesinizi duydum."),
                    new ConfrontationLine("", "(Murat'ın yüz ifadesi değişir.)"),
                    new ConfrontationLine("Murat", "Yıllarca onun yanında çalıştım. Her şeyi onun için yaptım. Ama o, bütün düzeni bir gecede değiştirmeye karar verdi."),
                    new ConfrontationLine("Sen", "Bu yüzden mi onu öldürdünüz?"),
                    new ConfrontationLine("Murat", "(uzun sessizlik) Böyle bitmesini istememiştim. Beni dinlemiyordu. Bir anlık öfke... sonra her şey çok hızlı oldu."),
                },
            },
        };

        [SerializeField] private ConfrontationLine[] finalA =
        {
            new ConfrontationLine("Sen", "Selim'in nerede olduğunu da biliyorum. Çalışma odasındaki panelin arkasında."),
            new ConfrontationLine("Murat", "Demek oraya kadar gittiniz..."),
            new ConfrontationLine("Sen", "Artık saklayacak hiçbir şeyiniz kalmadı."),
        };
        [SerializeField, TextArea(2, 4)] private string epilogueA = "Selim Varol'un yeni vasiyeti, ölümünden sonra yürürlüğe girdi.";

        [SerializeField] private ConfrontationLine[] finalB =
        {
            new ConfrontationLine("Sen", "Selim'e ne yaptığınızı biliyorum. Nerede olduğunu bilmiyorum ama bu gece kaybolmasının arkasında siz varsınız."),
            new ConfrontationLine("Murat", "Her şeyi bildiğinizi sanıyorsunuz. Ama bilmediğiniz çok şey var."),
            new ConfrontationLine("Sen", "Yeterince şey biliyorum."),
        };
        [SerializeField, TextArea(2, 4)] private string epilogueB = "Selim Varol'un cesedi üç gün sonra bulundu.";

        public const string EndingAFlag = "endingA";
        public const string EndingBFlag = "endingB";

        private int wrongCount;
        private bool waiting;
        private EvidenceData picked;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            AccusationController.Instance.OnCorrectAccusation += Begin;
            ui.OnContinue += () => waiting = false;
            ui.OnEvidencePicked += e => { picked = e; waiting = false; };
        }

        public void Begin()
        {
            StopAllCoroutines();
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            wrongCount = 0;
            ui.Open();
            UpdateStrikes();

            foreach (ConfrontationLine line in intro) yield return Say(line);

            foreach (Objection obj in objections)
            {
                while (true)
                {
                    picked = null;
                    waiting = true;
                    ui.ShowEvidenceChoice("Murat", obj.objection, EvidenceManager.Instance.Collected);
                    yield return new WaitWhile(() => waiting);

                    if (picked != null && Array.IndexOf(obj.acceptedIds, picked.evidenceId) >= 0)
                    {
                        Debug.Log($"[Yüzleşme] {picked.evidenceId} kabul edildi");
                        foreach (ConfrontationLine line in obj.afterCorrect) yield return Say(line);
                        break;
                    }

                    wrongCount++;
                    UpdateStrikes();
                    Debug.Log($"[Yüzleşme] {picked?.evidenceId} yanlış ({wrongCount}/{allowedWrong + 1})");
                    yield return Say(new ConfrontationLine("Murat", WrongReplyFor(obj, picked)));

                    if (wrongCount > allowedWrong)
                    {
                        ui.Close();
                        GameOverController.Instance.TriggerGameOver(failOutcome);
                        yield break;
                    }
                }
            }

            bool foundBody = StoryFlags.Instance.Has(StoryFlagIds.FoundSelimBody);
            foreach (ConfrontationLine line in foundBody ? finalA : finalB) yield return Say(line);

            StoryFlags.Instance.Set(foundBody ? EndingAFlag : EndingBFlag);
            if (sirenSound != null) sirenSound.Play();
            ui.Close();
            GameManager.Instance.SetState(GameState.Ending);
            endingUI.Show(foundBody ? "Final A – Gerçek" : "Final B – Eksik Parça",
                          foundBody ? epilogueA : epilogueB,
                          foundBody ? "Başarım: Selim'i buldun." : "");
        }

        private IEnumerator Say(ConfrontationLine line)
        {
            waiting = true;
            ui.ShowLine(line.speaker, line.text);
            yield return new WaitWhile(() => waiting);
        }

        private static string WrongReplyFor(Objection obj, EvidenceData e)
        {
            if (e != null)
                foreach (WrongReply w in obj.wrongReplies)
                    if (w.evidenceId == e.evidenceId) return w.reply;
            return obj.defaultWrongReply;
        }

        private void UpdateStrikes()
        {
            int left = allowedWrong + 1 - wrongCount;
            ui.SetStrikes(left);
        }
    }
}
