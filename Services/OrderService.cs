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

        [Description("Gets the current status of a customer's order by its order ID.")]
        public string GetOrderStatus(
            [Description("Numeric order ID, for example 101")] int orderId)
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
