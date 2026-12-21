using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TheLastGuest.NPC;

namespace TheLastGuest.UI
{
    // Alt diyalog paneli: portre, isim, daktilo efektli metin, 1–5 tuşlu seçenekler, yükleniyor göstergesi.
    // Sadece gösterir; kuralları DialogueManager uygular.
    // Diyalogda Time.timeScale = 0 olduğu için her şey unscaled time ile çalışır.
    public class DialogueUI : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text lineLabel;
        [SerializeField] private GameObject loadingIndicator;   // "…" yazısı

        [Header("Seçenekler")]
        [SerializeField] private Transform optionsContainer;     // Vertical Layout Group
        [SerializeField] private DialogueOptionButton optionPrefab;

        [Header("Daktilo")]
        [SerializeField] private float charactersPerSecond = 45f;
        [SerializeField] private bool waitAfterLine = true;   // satır bitince oyuncu basana kadar bekle
        [SerializeField] private string continueHint = "  <size=70%><color=#BBBBBB>[Boşluk / F / Tık] devam</color></size>";

        private readonly List<DialogueOptionButton> spawnedOptions = new List<DialogueOptionButton>();
        private Action<int> onOptionChosen;

        private void Awake()
        {
            panel.SetActive(false);
            if (loadingIndicator != null) loadingIndicator.SetActive(false);
        }

        public void Open(NPCProfile profile)
        {
            panel.SetActive(true);
            nameLabel.text = profile.displayName;
            lineLabel.text = "";

            bool hasPortrait = portrait != null && profile.portrait != null;
            if (portrait != null)
            {
                portrait.enabled = hasPortrait;
                portrait.sprite = profile.portrait;
            }
            ClearOptions();
        }

        public void Close()
        {
            ClearOptions();
            SetLoading(false);
            panel.SetActive(false);
        }

        public void SetLoading(bool isLoading)
        {
            if (loadingIndicator != null) loadingIndicator.SetActive(isLoading);
            if (isLoading) lineLabel.text = "";
        }

        // Metni harf harf yazar. Space veya sol tık ile tamamı hemen gösterilir.
        public IEnumerator TypeLine(string text)
        {
            lineLabel.text = text;
            lineLabel.maxVisibleCharacters = 0;
            lineLabel.ForceMeshUpdate();
            int total = lineLabel.textInfo.characterCount;

            yield return null;   // Seçeneği seçen tıklama bu metni atlatmasın

            float shown = 0f;
            while (lineLabel.maxVisibleCharacters < total)
            {
                if (SkipPressed()) break;
                shown += charactersPerSecond * Time.unscaledDeltaTime;
                lineLabel.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(shown));
                yield return null;
            }
            lineLabel.maxVisibleCharacters = total;

            if (!waitAfterLine) yield break;
            yield return null;   // metni tamamlatan basış bekleme adımını geçmesin
            lineLabel.text = text + continueHint;
            lineLabel.maxVisibleCharacters = 99999;
            while (!SkipPressed()) yield return null;
            lineLabel.text = text;
        }

        public void ShowOptions(List<string> labels, Action<int> onChosen)
        {
            ClearOptions();
            if (optionPrefab == null || optionsContainer == null)
            {
                Debug.LogError("[DialogueUI] Option Prefab veya Options Container atanmamış! DialogueCanvas → DialogueUI bileşenini kontrol et.", this);
                return;
            }
            onOptionChosen = onChosen;

            for (int i = 0; i < labels.Count; i++)
            {
                int index = i;   // Lambda için kopya (yoksa hepsi son değeri yakalar)
                DialogueOptionButton button = Instantiate(optionPrefab, optionsContainer);
                button.Setup(i + 1, labels[i], () => Choose(index));
                spawnedOptions.Add(button);
            }
        }

        public void ClearOptions()
        {
            foreach (DialogueOptionButton button in spawnedOptions)
            {
                if (button != null) Destroy(button.gameObject);
            }
            spawnedOptions.Clear();
            onOptionChosen = null;
        }

        private void Update()
        {
            if (onOptionChosen == null || Keyboard.current == null) return;

            // 1–9 tuşları seçenekleri seçer (Key.Digit1..Key.Digit9 sıralıdır)
            for (int i = 0; i < spawnedOptions.Count && i < 9; i++)
            {
                if (Keyboard.current[Key.Digit1 + i].wasPressedThisFrame)
                {
                    Choose(i);
                    return;
                }
            }
        }

        private void Choose(int index)
        {
            Action<int> callback = onOptionChosen;
            onOptionChosen = null;   // Aynı anda iki seçim olmasın
            callback?.Invoke(index);
        }

        private static bool SkipPressed()
        {
            bool space = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
            bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            bool f = Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
            return space || click || f;
        }
    }
}
