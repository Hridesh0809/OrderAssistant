using Microsoft.EntityFrameworkCore;
using OrderAssistant.Models;

namespace OrderAssistant.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<Order> Orders { get; set; }

        protected ApplicationDbContext()
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Order>()
                .Property(o => o.Amount)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Order>()
                .Property(o => o.Status)
                .HasMaxLength(50);

            modelBuilder.Entity<Order>()
                .HasData(
                    new Order(1, "Pending", 1500),
                    new Order(2, "Completed", 4200),
                    new Order(3, "Cancelled", 800)
                );
        }
    }
}

