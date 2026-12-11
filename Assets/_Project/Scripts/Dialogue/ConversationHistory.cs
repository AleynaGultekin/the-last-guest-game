using System.Collections.Generic;
using TheLastGuest.LLM;

namespace TheLastGuest.Dialogue
{
    // Her NPC için son N mesaj (LLM'e bağlam olarak gider, maliyet sınırı: GDD / Sinem planı kural 7).
    public class ConversationHistory
    {
        private readonly int maxMessages;
        private readonly Dictionary<string, List<ChatMessage>> byNpc = new Dictionary<string, List<ChatMessage>>();

        public ConversationHistory(int maxMessages)
        {
            this.maxMessages = maxMessages;
        }

        public void Add(string npcId, string role, string content)
        {
            if (!byNpc.TryGetValue(npcId, out List<ChatMessage> list))
            {
                list = new List<ChatMessage>();
                byNpc[npcId] = list;
            }

            list.Add(new ChatMessage { role = role, content = content });
            if (list.Count > maxMessages) list.RemoveAt(0);
        }

        // Kopya döner; LLMRequest'e konulduktan sonra değişmesin
        public List<ChatMessage> Get(string npcId)
        {
            return byNpc.TryGetValue(npcId, out List<ChatMessage> list)
                ? new List<ChatMessage>(list)
                : new List<ChatMessage>();
        }
    }
}
