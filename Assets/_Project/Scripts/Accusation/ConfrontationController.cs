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
        [Tooltip("Doluysa bu satır sadece bu kanıt (örn. K6) toplandıysa söylenir")]
        public string onlyIfHas;
        [Tooltip("Doluysa bu satır sadece bu kanıt toplanmadıysa söylenir")]
        public string onlyIfMissing;
        public ConfrontationLine() { }
        public ConfrontationLine(string speaker, string text) { this.speaker = speaker; this.text = text; }
        public ConfrontationLine(string speaker, string text, string onlyIfHas, string onlyIfMissing)
        { this.speaker = speaker; this.text = text; this.onlyIfHas = onlyIfHas; this.onlyIfMissing = onlyIfMissing; }

        public bool ShouldPlay()
        {
            EvidenceManager em = EvidenceManager.Instance;
            if (!string.IsNullOrEmpty(onlyIfHas) && (em == null || !em.HasEvidence(onlyIfHas))) return false;
            if (!string.IsNullOrEmpty(onlyIfMissing) && em != null && em.HasEvidence(onlyIfMissing)) return false;
            return true;
        }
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

        [Header("Sonda Kemal'le konuşma (final ekranından önce)")]
        [SerializeField] private ConfrontationLine[] kemalMotive =
        {
            new ConfrontationLine("Kemal", "Demek Murat... Yıllarca Selim'in sağ kolu oldu. Vakfın her kuruşu onun elinden geçiyordu."),
            new ConfrontationLine("Sen", "Yeni vasiyet bağımsız denetim istiyordu. Denetim gelseydi vakıftan çektiği paralar ortaya çıkacaktı."),
        };

        // Kemal'in açıkladıkları toplanan isteğe bağlı kanıtlara göre değişir:
        // K3 yeni vasiyet, K6 yangın fotoğrafı (Kemal itiraf eder ve tutuklanır), K7 Kemal'in mektubu.
        // Her satırın "Only If Has / Only If Missing" alanı var.
        [SerializeField] private ConfrontationLine[] kemalReveal =
        {
            new ConfrontationLine("Sen", "Necdet Tunç'u tanıyordunuz. Yeni vasiyette onun ailesine bir pay ayrılmış. Kim bu aile?", "K3", ""),
            new ConfrontationLine("Kemal", "Sensin, evlat.", "K3", ""),
            new ConfrontationLine("Sen", "Kütüphanedeki o yangın fotoğrafı... O gece üçünüz de oradaydınız.", "K6", ""),
            new ConfrontationLine("Kemal", "Evet. 1998'deki o yangında baban Necdet hayatını kaybetti. Şirketi Selim aldı. Olanları hep birlikte örtbas ettik: Selim, Murat ve ben.", "K6", ""),
            new ConfrontationLine("Kemal", "Baban Necdet'ti. Selim'in eski ortağıydı. Gerisini bana sorma, evlat.", "K3", "K6"),
            new ConfrontationLine("Kemal", "Sen o zaman çok küçüktün. Annen seni alıp şehirden gitti. Ben de yıllarca uzaktan göz kulak oldum.", "K3", ""),
            new ConfrontationLine("Sen", "Selim'in size yazdığı mektubu gördüm. O yüzden geldim. Davetli bile değildim."),
            new ConfrontationLine("Kemal", "Biliyorum. Seni çağırmadım ama geleceğini tahmin etmeliydim. Selim o mektupta sonunda gerçeği anlatacağını yazıyordu. Murat ondan önce davrandı."),
            new ConfrontationLine("Sen", "Bu evde sizin bir mektubunuzu da buldum. Mart 1999. Selim'e yazmışsınız.", "K7", ""),
            new ConfrontationLine("Kemal", "O mektubu Selim'e gönderdim. Hiç cevap gelmedi. Önemsemediğini düşündüm... Demek yıllarca saklamış.", "K7", ""),
            new ConfrontationLine("Kemal", "Bu sefer susmayacağım. Polise o geceyi de anlatacağım. Beni de götürsünler.", "K6", ""),
            new ConfrontationLine("Sen", "Babam...", "K3", ""),
            new ConfrontationLine("Kemal", "Neyi anlatacağını artık hiç öğrenemeyeceğiz. Bazı şeyler geçmişte kalsa daha iyi.", "", "K3"),
        };

        [SerializeField] private ConfrontationLine[] kemalEndA =
        {
            new ConfrontationLine("Kemal", "Selim'i buldun, katilini de buldun. Şimdi sıra bende.", "K6", ""),
            new ConfrontationLine("Kemal", "Selim'i buldun, katilini de buldun. Gerisini polise bırak.", "", "K6"),
        };
        [SerializeField] private ConfrontationLine[] kemalEndB =
        {
            new ConfrontationLine("Kemal", "Murat'ı yakalattın... ama Selim hâlâ ortada yok."),
            new ConfrontationLine("Sen", "Bu evde bir yerde olmalı."),
            new ConfrontationLine("Kemal", "Bazı sırlar bu evle birlikte gömülmek ister. Ama sen pes edecek biri değilsin; çocukken de değildin."),
        };

        [Header("Kemal itiraf ederse (K6)")]
        [SerializeField] private ConfrontationLine[] kemalArrest =
        {
            new ConfrontationLine("", "Polis, Murat'la birlikte Kemal'i de gözaltına aldı.", "K6", ""),
        };
        [SerializeField, TextArea(1, 3)] private string kemalArrestEpilogue = "Kemal, 1998 yangınının örtbas edildiğini itiraf etti ve gözaltına alındı.";
        [SerializeField] private string kemalArrestEvidence = "K6";
        public const string KemalArrestedFlag = "kemalArrested";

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
            foreach (ConfrontationLine line in kemalMotive) yield return Say(line);
            foreach (ConfrontationLine line in kemalReveal) yield return Say(line);
            foreach (ConfrontationLine line in foundBody ? kemalEndA : kemalEndB) yield return Say(line);
            foreach (ConfrontationLine line in kemalArrest) yield return Say(line);
            bool kemalConfessed = EvidenceManager.Instance != null && EvidenceManager.Instance.HasEvidence(kemalArrestEvidence);
            if (kemalConfessed) StoryFlags.Instance.Set(KemalArrestedFlag);
            ui.Close();
            GameManager.Instance.SetState(GameState.Ending);
            endingUI.Show(foundBody ? "Final A – Gerçek" : "Final B – Eksik Parça",
                          (foundBody ? epilogueA : epilogueB) + (kemalConfessed ? "\n\n" + kemalArrestEpilogue : ""),
                          foundBody ? "Başarım: Selim'i buldun." : "");
        }

        private IEnumerator Say(ConfrontationLine line)
        {
            if (line == null || !line.ShouldPlay()) yield break;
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
