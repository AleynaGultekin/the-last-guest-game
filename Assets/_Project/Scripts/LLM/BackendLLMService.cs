using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace TheLastGuest.LLM
{
    // Unity → FastAPI backend (127.0.0.1:8000) → Claude API.
    // Risk kuralları (Sinem'in planı): 10 sn zaman aşımı, oyun başına istek sınırı,
    // backend kapalıysa bir süre hiç denememe. Oyuncu hiçbir zaman hata mesajı görmez.
    public class BackendLLMService : MonoBehaviour, ILLMService
    {
        [SerializeField] private string baseUrl = "http://127.0.0.1:8000";
        [SerializeField] private int timeoutSeconds = 10;
        [Tooltip("Bir oyunda en fazla kaç istek gönderilir (maliyet sınırı)")]
        [SerializeField] private int maxRequestsPerGame = 80;
        [Tooltip("Backend'e ulaşılamazsa bu kadar saniye LLM'siz devam edilir")]
        [SerializeField] private float retryAfterFailureSeconds = 30f;
        [SerializeField] private bool logRequests = true;

        private int requestsSent;
        private float unavailableUntil = -1f;

        public bool IsAvailable =>
            !LLMSettings.OfflineMode &&
            requestsSent < maxRequestsPerGame &&
            Time.realtimeSinceStartup >= unavailableUntil;

        private void Start()
        {
            if (!LLMSettings.OfflineMode) StartCoroutine(CheckHealth());
        }

        // Oyun başında backend açık mı diye bakar. Kapalıysa ilk diyalogda 10 sn beklenmez.
        private IEnumerator CheckHealth()
        {
            using (UnityWebRequest web = UnityWebRequest.Get(baseUrl + "/health"))
            {
                web.timeout = 3;
                yield return web.SendWebRequest();
                if (web.result != UnityWebRequest.Result.Success)
                {
                    MarkUnavailable($"health: {web.error}");
                }
                else if (logRequests)
                {
                    Debug.Log($"[LLM] Backend hazır: {web.downloadHandler.text}");
                }
            }
        }

        public IEnumerator RequestReply(LLMRequest request, Action<LLMResponse> onDone)
        {
            if (!IsAvailable)
            {
                onDone(null);
                yield break;
            }

            requestsSent++;
            string json = JsonUtility.ToJson(request);
            float startTime = Time.realtimeSinceStartup;

            using (UnityWebRequest web = new UnityWebRequest(baseUrl + "/npc/reply", "POST"))
            {
                web.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                web.downloadHandler = new DownloadHandlerBuffer();
                web.SetRequestHeader("Content-Type", "application/json");
                web.timeout = timeoutSeconds;

                yield return web.SendWebRequest();
                float elapsed = Time.realtimeSinceStartup - startTime;

                if (web.result != UnityWebRequest.Result.Success)
                {
                    MarkUnavailable(web.error);
                    onDone(null);
                    yield break;
                }

                LLMResponse response = null;
                try
                {
                    response = JsonUtility.FromJson<LLMResponse>(web.downloadHandler.text);
                }
                catch (ArgumentException)
                {
                    // JSON bozuk → aşağıda null olarak ele alınır
                }

                if (response == null || !response.ok)
                {
                    if (logRequests) Debug.LogWarning($"[LLM] Geçersiz cevap ({elapsed:F1} sn): {response?.error}");
                    onDone(null);
                    yield break;
                }

                if (logRequests) Debug.Log($"[LLM] {request.npcId} ({elapsed:F1} sn) [{response.emotion}] {response.reply} | takip: {response.followUp}");
                onDone(response);
            }
        }

        private void MarkUnavailable(string reason)
        {
            unavailableUntil = Time.realtimeSinceStartup + retryAfterFailureSeconds;
            if (logRequests) Debug.LogWarning($"[LLM] Backend'e ulaşılamadı ({reason}). {retryAfterFailureSeconds} sn sabit cevaplarla devam.");
        }
    }
}
