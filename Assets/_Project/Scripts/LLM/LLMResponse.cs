using System;

namespace TheLastGuest.LLM
{
    // Backend'deki NpcResponse ile aynı alanlar
    [Serializable]
    public class LLMResponse
    {
        public bool ok;
        public string reply;
        public string emotion;      // calm | nervous | angry | afraid | friendly
        public string playerTone;   // polite | neutral | accusing | threatening
        public string followUp;
        public string error;
    }
}