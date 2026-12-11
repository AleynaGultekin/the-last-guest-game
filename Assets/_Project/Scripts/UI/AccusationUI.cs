using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastGuest.Accusation;
using TheLastGuest.Core;
using TheLastGuest.Evidence;
using TheLastGuest.NPC;

namespace TheLastGuest.UI
{
    // Suçlama ekranı: 1) şüpheli, 2) motif kanıtı, 3) fırsat kanıtı, 4) onay.
    // Kanıt listesi Kanıt Günlüğü'ndeki (toplanan) kanıtlardır. Seçenek butonu olarak diyalogdaki OptionButton prefab'ı kullanılır.
    public class AccusationUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text summaryLabel;
        [SerializeField] private Transform optionsContainer;     // Vertical Layout Group
        [SerializeField] private DialogueOptionButton optionPrefab;
        [SerializeField] private Button backButton;

        private enum Step { Suspect, Motive, Opportunity, Confirm, Result }

        private Step step;
        private NPCProfile suspect;
        private EvidenceData motive;
        private EvidenceData opportunity;
        private readonly List<GameObject> spawned = new List<GameObject>();

        private void Start()
        {
            panel.SetActive(false);
            if (optionPrefab == null || optionsContainer == null)
                Debug.LogError("[AccusationUI] Option Prefab veya Options Container boş. Inspector'dan ata.");

            AccusationController.Instance.OnAccusationStarted += Open;
            AccusationController.Instance.OnCorrectAccusation += ShowCorrect;
            GameManager.Instance.OnStateChanged += state =>
            {
                if (state != GameState.Accusation) panel.SetActive(false);
            };
            backButton.onClick.AddListener(Back);
        }

        private void Open()
        {
            suspect = null; motive = null; opportunity = null;
            panel.SetActive(true);
            Show(Step.Suspect);
        }

        private void Back()
        {
            switch (step)
            {
                case Step.Suspect:
                case Step.Result: AccusationController.Instance.Cancel(); break;
                case Step.Motive: Show(Step.Suspect); break;
                case Step.Opportunity: Show(Step.Motive); break;
                case Step.Confirm: Show(Step.Opportunity); break;
            }
        }

        private void Show(Step newStep)
        {
            step = newStep;
            Clear();
            backButton.gameObject.SetActive(true);
            backButton.GetComponentInChildren<TMP_Text>().text = step == Step.Suspect ? "Vazgeç" : "Geri";

            switch (step)
            {
                case Step.Suspect:
                    titleLabel.text = "Selim'e ne olduysa, arkasında kim var?";
                    foreach (NPCProfile s in AccusationController.Instance.Suspects)
                    {
                        NPCProfile chosen = s;
                        AddOption(s.displayName, () => { suspect = chosen; Show(Step.Motive); });
                    }
                    break;

                case Step.Motive:
                    titleLabel.text = $"{suspect.displayName} bunu neden yapsın? Motif kanıtını seç.";
                    AddEvidenceOptions(e => { motive = e; Show(Step.Opportunity); });
                    break;

                case Step.Opportunity:
                    titleLabel.text = $"{suspect.displayName} bunu ne zaman yapabildi? Fırsat kanıtını seç.";
                    AddEvidenceOptions(e => { opportunity = e; Show(Step.Confirm); });
                    break;

                case Step.Confirm:
                    titleLabel.text = "Herkesin önünde suçlamak üzeresin. Emin misin?";
                    AddOption($"Suçla: {suspect.displayName}", () =>
                        AccusationController.Instance.Submit(suspect, motive, opportunity));
                    break;
            }
            UpdateSummary();
        }

        private void AddEvidenceOptions(System.Action<EvidenceData> onPick)
        {
            IReadOnlyList<EvidenceData> collected = EvidenceManager.Instance.Collected;
            if (collected.Count == 0)
            {
                titleLabel.text += "\n<size=80%><color=#999999>Henüz hiç kanıtın yok.</color></size>";
                return;
            }
            foreach (EvidenceData e in collected)
            {
                EvidenceData chosen = e;
                AddOption(e.displayName, () => onPick(chosen));
            }
        }

        // Doğru suçlamadan sonra. Yüzleşme (M5-3) gelince bu ekranın yerini o alacak.
        private void ShowCorrect()
        {
            // Yüzleşme kuruluysa ekranı ona bırak
            if (ConfrontationController.Instance != null) { Clear(); panel.SetActive(false); return; }

            step = Step.Result;
            Clear();
            titleLabel.text = $"{suspect.displayName} bir an sustu. Salondaki herkes ona döndü.";
            summaryLabel.text = "<color=#E8C46A>Doğru suçlama.</color> (Yüzleşme bir sonraki adımda eklenecek.)";
            backButton.GetComponentInChildren<TMP_Text>().text = "Kapat";
        }

        private void UpdateSummary()
        {
            string Name(Object o, string n) => o != null ? n : "<color=#777777>—</color>";
            summaryLabel.text =
                $"Şüpheli: {Name(suspect, suspect?.displayName)}\n" +
                $"Motif: {Name(motive, motive?.displayName)}\n" +
                $"Fırsat: {Name(opportunity, opportunity?.displayName)}";
        }

        private void AddOption(string text, System.Action onClick)
        {
            DialogueOptionButton button = Instantiate(optionPrefab, optionsContainer);
            button.Setup(spawned.Count + 1, text, onClick);
            spawned.Add(button.gameObject);
        }

        private void Clear()
        {
            foreach (GameObject go in spawned) Destroy(go);
            spawned.Clear();
        }
    }
}
