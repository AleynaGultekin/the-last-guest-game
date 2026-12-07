using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace TheLastGuest.LLM
{
    // GEÇİCİ TEST – S6'da BackendLLMService ile değiştirilecek.
    // Play'e basınca backend'e tek bir soru gönderir, cevabı Console'a yazar.
    public class BackendSmokeTest : MonoBehaviour
    {
        [SerializeField] private string url = "http://127.0.0.1:8000/npc/reply";
        [SerializeField] private int timeoutSeconds = 10;
        [SerializeField] private string npcId = "informant";
        [SerializeField, TextArea(2, 5)] private string systemPrompt =
            "Sen eski bir malikanede çalışan yaşlı bir uşaksın. Sadece Türkçe, en fazla 2 cümleyle konuş. Karakterden çıkma.";
        [SerializeField] private string question = "Ev sahibini en son ne zaman gördünüz?";

        private void Start()
        {
            StartCoroutine(SendTestRequest());
        }

        private IEnumerator SendTestRequest()
        {
            LLMRequest request = new LLMRequest
            {
                npcId = npcId,
                systemPrompt = systemPrompt,
                question = question
            };
            string json = JsonUtility.ToJson(request);

            Debug.Log($"[Backend] İstek gönderiliyor: {question}");
            float startTime = Time.realtimeSinceStartup;

            using (UnityWebRequest web = new UnityWebRequest(url, "POST"))
            {
                web.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                web.downloadHandler = new DownloadHandlerBuffer();
                web.SetRequestHeader("Content-Type", "application/json");
                web.timeout = timeoutSeconds;   // 10 sn içinde cevap yoksa vazgeç

                yield return web.SendWebRequest();   // Oyun donmaz, cevap gelene kadar bekler
                float elapsed = Time.realtimeSinceStartup - startTime;

                // 1) Backend'e hiç ulaşılamadı (kapalı, timeout...)
                if (web.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"[Backend] Ulaşılamadı ({elapsed:F1} sn): {web.error} → fallback gösterilecek");
                    yield break;
                }

                // 2) JSON'u çöz
                LLMResponse response;
                try
                {
                    response = JsonUtility.FromJson<LLMResponse>(web.downloadHandler.text);
                }
                catch (ArgumentException)
                {
                    Debug.LogWarning("[Backend] JSON okunamadı → fallback gösterilecek");
                    yield break;
                }

                // 3) Backend "ok: false" dediyse
                if (response == null || !response.ok)
                {
                    Debug.LogWarning($"[Backend] Geçersiz cevap ({elapsed:F1} sn): {response?.error} → fallback gösterilecek");
                    yield break;
                }

                Debug.Log($"[Backend] Cevap ({elapsed:F1} sn) [{response.emotion}] {response.reply}\nTakip sorusu: {response.followUp}");
            }
        }
    }
}