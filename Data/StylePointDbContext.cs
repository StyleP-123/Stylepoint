
using Microsoft.EntityFrameworkCore;
using StylePoint.Backend.Models;

namespace StylePoint.Backend.Data
{
    public class StylePointDbContext : DbContext
    {
        public StylePointDbContext(DbContextOptions<StylePointDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }

        public DbSet<Stylist> Stylists { get; set; }

        public DbSet<Service> Services { get; set; }

        public DbSet<Booking> Bookings { get; set; }

        public DbSet<AvailableTime> AvailableTimes { get; set; }
    }
}
