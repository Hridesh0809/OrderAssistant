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
        private readonly OrderService _orderService;

        public ChatController(IChatClient chatClient, ChatHistoryStore chatHistoryStore,
            OrderService orderService)
        {
            _chatClient = chatClient;
            _chatHistoryStore = chatHistoryStore;
            _orderService = orderService;
        }

        [HttpPost]
        public async Task<IActionResult> SendMessage(ChatRequest chatRequest, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(chatRequest.Message))
            {
                return BadRequest("Message is required");
            }

            var chatId = chatRequest.ConversationId ?? Guid.NewGuid().ToString();

            //Get or create history to remember the conversation
            var history = _chatHistoryStore.GetOrCreate(chatId,
                "You are an order support assistant. Reply briefly in the user's language. Do not guess. Always report the order status exactly as the latest tool result returns it, even if an earlier reply said something else. Do not mention websites or apps.");
            
            _chatHistoryStore.Add(history, ChatRole.User, chatRequest.Message);

            //add tool if message has any digit - a guard to avoid tool call if no order id available in message
            var options = new ChatOptions { Temperature = 0 };

            if (chatRequest.Message.Any(char.IsDigit))
            {
                options.Tools = [AIFunctionFactory.Create(_orderService.GetOrderStatusAsync)];
            }

            var response = await _chatClient.GetResponseAsync(
                history, options, cancellationToken: cancellationToken);

            //response.Messages holds the tool calling details
            Console.WriteLine(response.Messages);

            //Add response in history
            _chatHistoryStore.Add(history, ChatRole.Assistant, response.Text);

            return Ok(new { conversationId = chatId, reply = response.Text });
        }
    }
}
