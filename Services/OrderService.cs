using System.ComponentModel;
using OrderAssistant.Models;

namespace OrderAssistant.Services
{
    public class OrderService
    {
        private readonly List<Order> orders =
        [
            new(101, "Order In-Transit", 50000),
            new(102, "Order Created", 500),
            new(103, "Pickup pending", 1500)
        ];

        [Description("Gets order status. Use only when the user asks about an order and has given a numeric order ID. Never guess the ID.")]
        public string GetOrderStatus(
            [Description("Order ID exactly as given by the user")] int orderId)
        {
            var orderRecord = orders.FirstOrDefault(x=>x.Id== orderId);
            if(orderRecord != null)
            {
                return orderRecord.Status ?? "Can't find the status right now.";
            }

            return "Order not found";
        }
    }
}
