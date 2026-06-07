using Microsoft.EntityFrameworkCore;
using WarbornWebAPI.Models;

namespace WarbornWebAPI.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Member> Members { get; set; }
        public DbSet<Clan> Clans { get; set; }
        public DbSet<JoinClanRequest> JoinClanRequests { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Member>(entity =>
            {
                entity.HasIndex(m => m.Name).IsUnique();
                entity.HasIndex(m => m.Email).IsUnique();
            });

            modelBuilder.Entity<Clan>(entity =>
            {
                entity.HasIndex(c => c.Name).IsUnique();
            });
        }
    }
}
