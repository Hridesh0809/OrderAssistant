using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderAssistant.Data;
using OrderAssistant.Messaging;
using OrderAssistant.Models;

namespace OrderAssistant.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class OrderController(ApplicationDbContext context, OrderStatusProducer producer) : ControllerBase
    {
        private readonly ApplicationDbContext _context = context;
        private readonly OrderStatusProducer _producer = producer;
        private static readonly string[] Allowed = ["Pending", "Shipped", "Completed", "Cancelled"];


        [HttpPut("{id:int}/status")]
        public async Task<IActionResult> UpdateStatus(int id, UpdateStatusRequest request, CancellationToken ct)
        {
            if (!Allowed.Contains(request.Status))
                return BadRequest("Invalid status");

            if (!await _context.Orders.AnyAsync(o => o.Id == id, ct))
                return NotFound();

            var evt = new OrderStatusChanged(Guid.NewGuid(), id, request.Status, DateTimeOffset.UtcNow);
            await _producer.PublishAsync(evt, ct);

            return Accepted(new { evt.EventId });
        }


        [HttpPost("{id:int}/cancel")]
        public async Task<IActionResult> Cancel(int id, CancellationToken ct)
        {
            var order = await _context.Orders
                .AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, ct);

            if (order is null) return NotFound();

            if (order.Status != "Pending") return Conflict("Only pending orders can be cancelled.");

            var evt = new OrderStatusChanged(Guid.NewGuid(), id, "Cancelled", DateTimeOffset.UtcNow);
            await producer.PublishAsync(evt, ct);
            return Accepted(new { evt.EventId });
        }
    }
}
