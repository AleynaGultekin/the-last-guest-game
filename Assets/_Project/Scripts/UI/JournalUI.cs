using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using TheLastGuest.Core;
using TheLastGuest.Evidence;

namespace TheLastGuest.UI
{
    // Kanıt Günlüğü (Tab). Zincirler ayrı başlıklar altında, tamamlanan zincir işaretli (GDD 5.1, 6.7).
    // Açıkken oyun durur (GameState.Paused). Metin her açılışta ve yeni kanıtta yeniden yazılır.
    public class JournalUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text listLabel;      // Sol: zincirler ve kanıt adları
        [SerializeField] private TMP_Text detailLabel;    // Sağ: kanıtların açıklamaları
        [SerializeField] private ChainDefinition[] chains;
        [SerializeField] private string unknownText = "???";

        private bool isOpen;

        private void Start()
        {
            panel.SetActive(false);
            EvidenceManager.Instance.OnEvidenceCollected += _ => { if (isOpen) Refresh(); };
        }

        private void Update()
        {
            if (Keyboard.current == null) return;

            if (Keyboard.current.tabKey.wasPressedThisFrame)
            {
                if (isOpen) Close();
                else if (GameManager.Instance.State == GameState.Playing) Open();
            }
            else if (isOpen && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
            }
        }

        private void Open()
        {
            isOpen = true;
            panel.SetActive(true);
            GameManager.Instance.SetState(GameState.Paused);
            Refresh();
        }

        private void Close()
        {
            isOpen = false;
            panel.SetActive(false);
            if (GameManager.Instance.State == GameState.Paused)
                GameManager.Instance.SetState(GameState.Playing);
        }

        private void Refresh()
        {
            IReadOnlyList<EvidenceData> collected = EvidenceManager.Instance.Collected;
            HashSet<string> inAChain = new HashSet<string>();
            StringBuilder list = new StringBuilder();

            foreach (ChainDefinition chain in chains)
            {
                bool done = StoryFlags.Instance.Has(chain.completedFlag);
                list.AppendLine(done ? $"<b>{chain.displayName}</b>  <color=#E8C46A>(tamamlandı)</color>"
                                     : $"<b>{chain.displayName}</b>");

                foreach (string id in chain.evidenceIds)
                {
                    inAChain.Add(id);
                    EvidenceData found = Find(collected, id);
                    list.AppendLine(found != null ? $"   • {found.displayName}" : $"   • <color=#777777>{unknownText}</color>");
                }
                list.AppendLine();
            }

            // Zincire ait olmayan kanıtlar (destek, Kemal'in sırrı, gizli oda...)
            list.AppendLine("<b>Diğer kanıtlar</b>");
            bool any = false;
            foreach (EvidenceData e in collected)
            {
                if (inAChain.Contains(e.evidenceId)) continue;
                list.AppendLine($"   • {e.displayName}");
                any = true;
            }
            if (!any) list.AppendLine("   <color=#777777>Henüz yok</color>");

            listLabel.text = list.ToString();
            detailLabel.text = BuildDetails(collected);
        }

        private static string BuildDetails(IReadOnlyList<EvidenceData> collected)
        {
            if (collected.Count == 0) return "<color=#777777>Henüz kanıt toplamadın.</color>";

            StringBuilder sb = new StringBuilder();
            // En son bulunan en üstte
            for (int i = collected.Count - 1; i >= 0; i--)
            {
                EvidenceData e = collected[i];
                sb.AppendLine($"<b>{e.displayName}</b>  <size=80%><color=#999999>{e.location}</color></size>");
                sb.AppendLine(e.description);
                sb.AppendLine();
            }
            return sb.ToString();
        }

        private static EvidenceData Find(IReadOnlyList<EvidenceData> list, string id)
        {
            foreach (EvidenceData e in list)
            {
                if (e.evidenceId == id) return e;
            }
            return null;
        }
    }
}
