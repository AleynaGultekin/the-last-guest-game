using UnityEngine;
using TMPro;

namespace TheLastGuest.NPC
{
    // Personelin kafasının üstündeki gösterge: "?" (fark etti / şüpheleniyor), "!" (alarm) ve şüphe çubuğu.
    // Kendi başına karar vermez; her karede personelin durumuna bakıp onu gösterir.
    public class StaffIndicator : MonoBehaviour
    {
        [SerializeField] private TMP_Text icon;              // "?" / "!" yazısı
        [SerializeField] private GameObject barRoot;         // çubuğun tamamı (gizle/göster)
        [SerializeField] private Transform barFill;          // dolan kısım
        [SerializeField] private Renderer barFillRenderer;   // dolan kısmın rengi için

        [SerializeField] private Color detectedColor = Color.yellow;
        [SerializeField] private Color suspiciousColor = new Color(1f, 0.5f, 0f);   // turuncu
        [SerializeField] private Color alertColor = Color.red;

        private StaffController staff;
        private Camera cam;

        private void Awake()
        {
            staff = GetComponentInParent<StaffController>();   // gösterge personelin çocuğu
        }

        // LateUpdate: NPC bu karede döndükten/hareket ettikten SONRA çalışır
        private void LateUpdate()
        {
            if (staff == null || staff.StateMachine == null) return;

            // Billboard: her zaman kameraya dönük dur
            if (cam == null) cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation;

            NPCState state = staff.StateMachine.Current;
            if (state == staff.PlayerDetected)      Show("?", detectedColor, false);
            else if (state == staff.Suspicious)     Show("?", suspiciousColor, true);
            else if (state == staff.AlertSecurity)  Show("!", alertColor, false);
            else                                    Hide();
        }

        private void Show(string symbol, Color color, bool showBar)
        {
            icon.gameObject.SetActive(true);
            icon.text = symbol;
            icon.color = color;

            barRoot.SetActive(showBar);
            if (!showBar) return;

            // Çubuk soldan sağa dolsun: genişlik = şüphe, merkez sola kaydırılır
            float s = staff.Suspicion;
            barFill.localScale = new Vector3(s, 1f, 1f);
            barFill.localPosition = new Vector3((s - 1f) * 0.5f, 0f, barFill.localPosition.z);
            barFillRenderer.material.color = Color.Lerp(detectedColor, alertColor, s);
        }

        private void Hide()
        {
            icon.gameObject.SetActive(false);
            barRoot.SetActive(false);
        }
    }
}