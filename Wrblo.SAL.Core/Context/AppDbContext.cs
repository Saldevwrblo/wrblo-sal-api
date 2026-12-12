using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Wrblo.SAL.Shared.Entities;

namespace Wrblo.SAL.Core.Context;

public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole, string>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<ApplicationUser> Users { get; set; }
    public DbSet<Campaign> Campaigns { get; set; }
    public DbSet<CampaignItem> CampaignItems { get; set; }
    public DbSet<Donation> Donations { get; set; }
    public DbSet<UserDonation> UserDonations { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.HasIndex(u => u.UserName)
                  .IsUnique();
        });

        modelBuilder.Entity<Campaign>(entity =>
        {
            entity.Property(campaign => campaign.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(campaign => campaign.Description)
                .HasMaxLength(4000);

            entity.Property(campaign => campaign.TotalCost)
                .HasPrecision(18, 2);

            entity.Property(campaign => campaign.TotalDonated)
                .HasPrecision(18, 2)
                .IsConcurrencyToken();

            entity.HasIndex(campaign => campaign.Status);

            entity.HasMany(campaign => campaign.Items)
                .WithOne(item => item.Campaign)
                .HasForeignKey(item => item.CampaignId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(campaign => campaign.Donations)
                .WithOne(donation => donation.Campaign)
                .HasForeignKey(donation => donation.CampaignId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CampaignItem>(entity =>
        {
            entity.Property(item => item.Description)
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(item => item.Cost)
                .HasPrecision(18, 2);

            entity.HasIndex(item => new { item.CampaignId, item.DisplayOrder });
        });

        modelBuilder.Entity<Donation>(entity =>
        {
            entity.Property(donation => donation.TotalDonated)
                .HasPrecision(18, 2);

            entity.Property(donation => donation.Currency)
                .HasMaxLength(3)
                .IsRequired();

            entity.Property(donation => donation.PaymentProvider)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(donation => donation.ProviderTransactionId)
                .HasMaxLength(200);

            entity.HasIndex(donation => new
                {
                    donation.PaymentProvider,
                    donation.ProviderTransactionId
                })
                .IsUnique()
                .HasFilter("\"ProviderTransactionId\" IS NOT NULL");

            entity.HasMany(donation => donation.UserDonations)
                .WithOne(userDonation => userDonation.Donation)
                .HasForeignKey(userDonation => userDonation.DonationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<UserDonation>(entity =>
        {
            entity.Property(userDonation => userDonation.UserId)
                .IsRequired();

            entity.Property(userDonation => userDonation.AmountDonated)
                .HasPrecision(18, 2);

            entity.HasIndex(userDonation => userDonation.UserId);
            entity.HasIndex(userDonation => userDonation.DonationId)
                .IsUnique();

            entity.HasOne(userDonation => userDonation.User)
                .WithMany()
                .HasForeignKey(userDonation => userDonation.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
