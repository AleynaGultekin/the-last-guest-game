using UnityEngine;

namespace TheLastGuest.Core
{
    // Bir kaybetme sonunun verisi: Game Over ekranında ne yazacak (GDD 5.5).
    [CreateAssetMenu(fileName = "FO_New", menuName = "The Last Guest/Fail Outcome")]
    public class FailOutcome : ScriptableObject
    {
        public string outcomeId = "ejected";
        public string title = "Malikaneden atıldın";
        [TextArea(2, 4)] public string message = "Güvenlik seni kapıya kadar götürdü: \"Burada olmamalısınız.\"";
    }
}
