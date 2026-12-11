using Microsoft.EntityFrameworkCore;
using WarbornWebAPI.Common;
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
                entity.Property(m => m.Name).HasMaxLength(50);
                entity.Property(m => m.Email).HasMaxLength(254);
                entity.Property(m => m.Role).HasMaxLength(20);
                entity.Property(m => m.ClanRole).HasMaxLength(20);
                entity.Property(m => m.DuelRank).HasMaxLength(50);

                entity.HasIndex(m => m.Name).IsUnique();
                entity.HasIndex(m => m.Email).IsUnique();
                entity.HasIndex(m => m.ClanId);

                entity.HasOne<Clan>()
                    .WithMany()
                    .HasForeignKey(m => m.ClanId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<Clan>(entity =>
            {
                entity.Property(c => c.Name).HasMaxLength(50);
                entity.Property(c => c.ClanRank).HasMaxLength(50);

                entity.HasIndex(c => c.Name).IsUnique();

                entity.HasOne<Member>()
                    .WithMany()
                    .HasForeignKey(c => c.LeaderId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<JoinClanRequest>(entity =>
            {
                entity.Property(j => j.Status).HasMaxLength(20);

                entity.Property(j => j.PendingMarker)
                    .HasComputedColumnSql(
                        $"CASE WHEN `Status` = '{JoinRequestStatuses.Pending}' THEN 1 ELSE NULL END",
                        stored: true);

                entity.HasIndex(j => new { j.ClanId, j.Status });
                entity.HasIndex(j => j.MemberId);
                entity.HasIndex(j => new { j.ClanId, j.MemberId, j.PendingMarker }).IsUnique();

                entity.HasOne<Clan>()
                    .WithMany()
                    .HasForeignKey(j => j.ClanId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne<Member>()
                    .WithMany()
                    .HasForeignKey(j => j.MemberId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
