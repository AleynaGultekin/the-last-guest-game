using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastGuest.UI
{
    // Diyalog seçenek butonu prefab'ının kökündeki script. Metni yazar ve tıklanınca haber verir.
    [RequireComponent(typeof(Button))]
    public class DialogueOptionButton : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;

        public void Setup(int number, string text, Action onClick)
        {
            label.text = $"{number}. {text}";
            Button button = GetComponent<Button>();
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onClick());
        }
    }
}
