using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TheLastGuest.Core;
using TheLastGuest.Evidence;

namespace TheLastGuest.UI
{
    // Yüzleşme ekranı. Akışı ConfrontationController yönetir; bu sadece gösterir ve tıklamayı haber verir.
    public class ConfrontationUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text speakerLabel;
        [SerializeField] private TMP_Text lineLabel;
        [SerializeField] private TMP_Text strikesLabel;
        [SerializeField] private Button continueButton;
        [SerializeField] private Transform optionsContainer;     // Grid Layout Group
        [SerializeField] private DialogueOptionButton optionPrefab;

        public event Action OnContinue;
        public event Action<EvidenceData> OnEvidencePicked;

        private readonly List<GameObject> spawned = new List<GameObject>();
        private bool lineShowing;

        private void Awake()
        {
            panel.SetActive(false);
            continueButton.onClick.AddListener(Continue);
        }

        private void Start()
        {
            GameManager.Instance.OnStateChanged += state =>
            {
                if (state == GameState.GameOver || state == GameState.Playing) Close();
            };
        }

        private void Update()
        {
            if (!lineShowing || Keyboard.current == null) return;
            if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)
                Continue();
        }

        public void Open() => panel.SetActive(true);

        public void Close()
        {
            Clear();
            lineShowing = false;
            panel.SetActive(false);
        }

        public void SetStrikes(int left) => strikesLabel.text = $"Kalan hak: {left}";

        public void ShowLine(string speaker, string text)
        {
            Clear();
            speakerLabel.text = speaker;
            lineLabel.text = text;
            continueButton.gameObject.SetActive(true);
            lineShowing = true;
        }

        public void ShowEvidenceChoice(string speaker, string objection, IReadOnlyList<EvidenceData> evidence)
        {
            Clear();
            lineShowing = false;
            continueButton.gameObject.SetActive(false);
            speakerLabel.text = speaker;
            lineLabel.text = $"{objection}\n<size=75%><color=#E8C46A>Hangi kanıtı gösteriyorsun?</color></size>";

            foreach (EvidenceData e in evidence)
            {
                EvidenceData chosen = e;
                DialogueOptionButton button = Instantiate(optionPrefab, optionsContainer);
                button.Setup(spawned.Count + 1, e.displayName, () => OnEvidencePicked?.Invoke(chosen));
                spawned.Add(button.gameObject);
            }
        }

        private void Continue()
        {
            if (!lineShowing) return;
            lineShowing = false;
            OnContinue?.Invoke();
        }

        private void Clear()
        {
            foreach (GameObject go in spawned) Destroy(go);
            spawned.Clear();
        }
    }
}
