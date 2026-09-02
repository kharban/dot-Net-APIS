using Aleefi.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Infrastructure.Data;

public class AleefiDbContext : DbContext
{
    public AleefiDbContext(DbContextOptions<AleefiDbContext> options) : base(options) { }

    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Provider> Providers => Set<Provider>();
    public DbSet<ProviderHomePhoto> ProviderHomePhotos => Set<ProviderHomePhoto>();
    public DbSet<AvailabilitySlot> AvailabilitySlots => Set<AvailabilitySlot>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<ServiceCategory> ServiceCategories => Set<ServiceCategory>();
    public DbSet<SitterService> SitterServices => Set<SitterService>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingPet> BookingPets => Set<BookingPet>();
    public DbSet<BookingReportCard> BookingReportCards => Set<BookingReportCard>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Payout> Payouts => Set<Payout>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<CmsContent> CmsContents => Set<CmsContent>();
    public DbSet<Faq> Faqs => Set<Faq>();
    public DbSet<Setting> Settings => Set<Setting>();
    public DbSet<Otp> Otps => Set<Otp>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AppUser>(e =>
        {
            e.HasIndex(x => x.PhoneNumber).IsUnique();
            e.HasOne(x => x.Customer).WithOne(x => x.AppUser)
                .HasForeignKey<Customer>(x => x.AppUserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Provider).WithOne(x => x.AppUser)
                .HasForeignKey<Provider>(x => x.AppUserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AdminUser>(e =>
        {
            e.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<ServiceCategory>(e =>
        {
            e.HasIndex(x => x.Type).IsUnique();
        });

        modelBuilder.Entity<SitterService>(e =>
        {
            e.HasIndex(x => new { x.ProviderId, x.ServiceCategoryId }).IsUnique();
            e.HasOne(x => x.Provider).WithMany(x => x.Services)
                .HasForeignKey(x => x.ProviderId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.ServiceCategory).WithMany(x => x.SitterServices)
                .HasForeignKey(x => x.ServiceCategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AvailabilitySlot>(e =>
        {
            e.HasIndex(x => new { x.ProviderId, x.Date }).IsUnique();
            e.HasOne(x => x.Provider).WithMany(x => x.AvailabilitySlots)
                .HasForeignKey(x => x.ProviderId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ProviderHomePhoto>(e =>
        {
            e.HasOne(x => x.Provider).WithMany(x => x.HomePhotos)
                .HasForeignKey(x => x.ProviderId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Pet>(e =>
        {
            e.HasOne(x => x.Customer).WithMany(x => x.Pets)
                .HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Booking>(e =>
        {
            e.HasOne(x => x.Customer).WithMany(x => x.Bookings)
                .HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Provider).WithMany(x => x.Bookings)
                .HasForeignKey(x => x.ProviderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ServiceCategory).WithMany()
                .HasForeignKey(x => x.ServiceCategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BookingPet>(e =>
        {
            e.HasOne(x => x.Booking).WithMany(x => x.BookingPets)
                .HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Pet).WithMany(x => x.BookingPets)
                .HasForeignKey(x => x.PetId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BookingReportCard>(e =>
        {
            e.HasOne(x => x.Booking).WithMany(x => x.ReportCards)
                .HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Payment>(e =>
        {
            e.HasOne(x => x.Booking).WithOne(x => x.Payment)
                .HasForeignKey<Payment>(x => x.BookingId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Payout>(e =>
        {
            e.HasOne(x => x.Provider).WithMany()
                .HasForeignKey(x => x.ProviderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Booking).WithMany()
                .HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Review>(e =>
        {
            e.HasOne(x => x.Booking).WithOne(x => x.Review)
                .HasForeignKey<Review>(x => x.BookingId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Customer).WithMany()
                .HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Provider).WithMany()
                .HasForeignKey(x => x.ProviderId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ChatMessage>(e =>
        {
            e.HasOne(x => x.Booking).WithMany(x => x.Messages)
                .HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Notification>(e =>
        {
            e.HasOne(x => x.AppUser).WithMany()
                .HasForeignKey(x => x.AppUserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Setting>(e =>
        {
            e.HasIndex(x => x.Key).IsUnique();
        });

        modelBuilder.Entity<Otp>(e =>
        {
            e.HasIndex(x => x.PhoneNumber);
        });
    }
}
