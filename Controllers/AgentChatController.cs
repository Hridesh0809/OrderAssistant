using System.Text.RegularExpressions;
using Microsoft.Agents.AI;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using OrderAssistant.Messaging;
using OrderAssistant.Models;
using OrderAssistant.Services;

namespace OrderAssistant.Controllers
{
    [ApiController]
    //[Route("[controller]")]
    [Route("agent/chat")]
    public class AgentChatController : ControllerBase
    {
        private readonly IChatClient _chatClient;
        private readonly ChatHistoryStore _chatHistoryStore;
        private readonly OrderService _orderService;
        private readonly OrderStatusProducer _producer;

        public AgentChatController(IChatClient chatClient, ChatHistoryStore chatHistoryStore,
            OrderService orderService, OrderStatusProducer producer)
        {
            _chatClient = chatClient;
            _chatHistoryStore = chatHistoryStore;
            _orderService = orderService;
            _producer = producer;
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
                "You are an order support assistant. Reply briefly in the user's language. Do not guess. Always report the order status exactly as the latest tool result returns it, even if an earlier reply said something else. Do not mention websites or apps. \r\n " +
                "You cannot cancel orders yourself. Never say an order is cancelled unless a tool result says so.");

            _chatHistoryStore.Add(history, ChatRole.User, chatRequest.Message);

            var match = Regex.Match(chatRequest.Message.Trim(),
                @"^confirm cancel (\d{1,9})$", RegexOptions.IgnoreCase);

            if (match.Success)
            {
                var orderId = int.Parse(match.Groups[1].Value);
                var reply = await ConfirmCancelOrder(orderId, cancellationToken);
                _chatHistoryStore.Add(history, ChatRole.Assistant, reply);
                return Ok(new { conversationId = chatId, reply });
            }

            //add tool if message has any digit - a guard to avoid tool call if no order id available in message
            List<AITool> tools = [];
            if (chatRequest.Message.Any(char.IsDigit))
            {
                tools.Add(AIFunctionFactory.Create(_orderService.GetOrderStatusAsync));
                tools.Add(AIFunctionFactory.Create(_orderService.CheckCancellationAsync));
            }

            AIAgent agent = _chatClient.AsAIAgent(tools: tools);

            var runOptions = new ChatClientAgentRunOptions(new ChatOptions { Temperature = 0 });
            var response = await agent.RunAsync(history, options: runOptions, cancellationToken: cancellationToken);

            //response.Messages holds the tool calling details
            Console.WriteLine(response.Messages);

            //Add response in history
            _chatHistoryStore.Add(history, ChatRole.Assistant, response.Text);

            return Ok(new { conversationId = chatId, reply = response.Text });
        }

        /// <summary>
        /// Method to call to publish and event to update order status "Cancelled"
        /// </summary>
        /// <param name="orderId"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        private async Task<string> ConfirmCancelOrder(int orderId, CancellationToken cancellationToken)
        {
            if (!await _orderService.CanCancelAsync(orderId, cancellationToken))
            {
                return $"Order {orderId} cannot be cancelled.";
            }

            await _producer.PublishAsync(
                new OrderStatusChanged(Guid.NewGuid(), orderId, "Cancelled", DateTimeOffset.UtcNow),
                cancellationToken);

            return $"Cancellation requested for order {orderId}.";
        }
    }
}
