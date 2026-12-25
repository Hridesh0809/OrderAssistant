using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using OrderAssistant.Models;
using OrderAssistant.Services;

namespace OrderAssistant.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class ChatController : ControllerBase
    {
        private readonly IChatClient _chatClient;
        private readonly ChatHistoryStore _chatHistoryStore;

        public ChatController(IChatClient chatClient, ChatHistoryStore chatHistoryStore)
        {
            _chatClient = chatClient;
            _chatHistoryStore = chatHistoryStore;
        }

        [HttpPost]
        public async Task<IActionResult> SendMessage(ChatRequest chatRequest, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(chatRequest.Message))
            {
                return BadRequest("Message is required");
            }

            var chatId = chatRequest.ConversationId ?? Guid.NewGuid().ToString();

            //List<ChatMessage> messages = [
            //    new(ChatRole.System,
            //        "You are an order support assistant. Reply briefly in the user's language. Do not guess."),
            //        new(ChatRole.User, chatRequest.Message)
            //        ];

            //var response = await _chatClient.GetResponseAsync(chatRequest.ToString(), null, cancellationToken);
            //return Ok(new { conversationId = chatId, reply = response.Text });

            var history = _chatHistoryStore.GetOrCreate(chatId, "You are an order support assistant. Reply briefly in the user's language. Do not guess.");
            _chatHistoryStore.Add(history, ChatRole.User, chatRequest.Message);

            var response = await _chatClient.GetResponseAsync(
                history, cancellationToken: cancellationToken);

            //Add reply in chat
            _chatHistoryStore.Add(history, ChatRole.Assistant, response.Text);

            return Ok(new { conversationId = chatId, reply = response.Text });
        }
    }
}
