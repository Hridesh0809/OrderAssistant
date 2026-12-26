using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using OrderAssistant.Data;
using OrderAssistant.Models;

namespace OrderAssistant.Services
{
    public class OrderService
    {
        private readonly ApplicationDbContext _context;

        public OrderService(ApplicationDbContext context)
        {
            _context = context;
        }

        [Description("Gets order status. Use only when the user asks about an order and has given a numeric order ID. Never guess the ID.")]
        public async Task<string> GetOrderStatusAsync(
            [Description("Order ID exactly as given by the user")] int orderId,
            CancellationToken cancellationToken = default)
        {
            var orderRecord = await _context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == orderId, cancellationToken);

            if (orderRecord != null)
            {
                return string.IsNullOrWhiteSpace(orderRecord.Status) ? "Can't find the status right now."
                    : $"Order {orderId} current status is '{orderRecord.Status}'."; ;
            }

            return "Order not found";
        }
    }
}
