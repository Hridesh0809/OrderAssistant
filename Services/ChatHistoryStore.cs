using System.Collections.Concurrent;
using Microsoft.Extensions.AI;

namespace OrderAssistant.Services
{
    public class ChatHistoryStore
    {
        private const int MaxMessage = 20;

        private readonly ConcurrentDictionary<string, List<ChatMessage>> _conversations = new();

        public List<ChatMessage> GetOrCreate(string conversationId, string systemPrompt) =>
        _conversations.GetOrAdd(
            conversationId,
            _ => [new ChatMessage(ChatRole.System, systemPrompt)]);

        public void Add(List<ChatMessage> history, ChatRole role, string text)
        {
            history.Add(new ChatMessage(role, text));

            //maintain length - 0 index is for system prompt - should not be removed
            while (history.Count > MaxMessage + 1)
            {
                history.RemoveAt(1);
            }
        }
    }
}
