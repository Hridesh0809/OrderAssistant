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


        [Description("Checks whether an order can be cancelled. Use only when the user asks to cancel an order. This does not cancel it.")]
        public async Task<string> CheckCancellationAsync(
            [Description("Order ID exactly as given by the user")] int orderId,
            CancellationToken cancellationToken = default)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

            if (order is null) return "Order not found";

            return order.Status == "Pending"
                ? $"Order {orderId} can be cancelled but is NOT cancelled yet. Ask the user to confirm using POST /orders/{orderId}/cancel."
                : $"Order {orderId} cannot be cancelled because its status is '{order.Status}'.";
        }

        /// <summary>
        /// Mthod to check if order with orderId can be cancelled or not
        /// </summary>
        /// <param name="orderId"></param>
        /// <param name="ct"></param>
        /// <returns>true/false</returns>
        public Task<bool> CanCancelAsync(int orderId, CancellationToken ct) =>
            _context.Orders.AnyAsync(o => o.Id == orderId && o.Status == "Pending", ct);
    }
}
