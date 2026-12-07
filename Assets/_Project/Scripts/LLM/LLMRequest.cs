using System;
using System.Collections.Generic;

namespace TheLastGuest.LLM
{
    // Backend'deki ChatMessage ile aynı alanlar
    [Serializable]
    public class ChatMessage
    {
        public string role;      // "user" (oyuncu) veya "assistant" (NPC)
        public string content;
    }

    // Backend'deki NpcRequest ile aynı alanlar (isimler birebir aynı olmalı!)
    [Serializable]
    public class LLMRequest
    {
        public string npcId;
        public string systemPrompt;
        public List<ChatMessage> history = new List<ChatMessage>();
        public string question;
    }
}