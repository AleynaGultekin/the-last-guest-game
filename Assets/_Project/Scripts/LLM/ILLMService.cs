using System;
using System.Collections;

namespace TheLastGuest.LLM
{
    // Diyalog sistemi LLM'e bu arayüz üzerinden ulaşır. Böylece backend yerine
    // başka bir servis (veya test sahtesi) takılabilir.
    public interface ILLMService
    {
        bool IsAvailable { get; }

        // Cevap gelince onDone çağrılır. Herhangi bir hata, zaman aşımı veya ok:false durumunda onDone(null).
        IEnumerator RequestReply(LLMRequest request, Action<LLMResponse> onDone);
    }
}
