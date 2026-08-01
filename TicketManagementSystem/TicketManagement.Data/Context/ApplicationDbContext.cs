using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TicketManagement.Models.Entities;

namespace TicketManagement.Data.Context
{
    /// <summary>
    /// Ana veritabanı bağlam sınıfı
    /// Entity Framework Core ve ASP.NET Identity entegrasyonu
    /// </summary>
    public class ApplicationDbContext : IdentityDbContext<User>
    {
        /// <summary>
        /// Constructor - bağlantı string'i ve options'ları alır
        /// </summary>
        /// <param name="options">DbContext options</param>
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // DbSet'ler - Veritabanı tablolarına karşılık gelen property'ler
        /// <summary>
        /// İş emirleri/talepler tablosu
        /// </summary>
        public DbSet<Request> Requests { get; set; } = null!;

        /// <summary>
        /// Talep notları tablosu  
        /// </summary>
        public DbSet<RequestNote> RequestNotes { get; set; } = null!;

        /// <summary>
        /// Bildirimler tablosu
        /// </summary>
        public DbSet<Notification> Notifications { get; set; } = null!;

        /// <summary>
        /// Talep işlem geçmişi tablosu
        /// </summary>
        public DbSet<RequestAuditLog> RequestAuditLogs { get; set; } = null!;

        /// <summary>
        /// Model oluşturma ve konfigürasyon
        /// Burada entity'ler arası ilişkiler ve kısıtlamalar tanımlanır
        /// </summary>
        /// <param name="builder">Model builder</param>
        protected override void OnModelCreating(ModelBuilder builder)
        {
            // ASP.NET Identity yapılandırmalarını uygula
            base.OnModelCreating(builder);

            // Request entity konfigürasyonu
            ConfigureRequest(builder);
            
            // RequestNote entity konfigürasyonu  
            ConfigureRequestNote(builder);
            
            // Notification entity konfigürasyonu
            ConfigureNotification(builder);
            
            // RequestAuditLog entity konfigürasyonu
            ConfigureRequestAuditLog(builder);
            
            // User entity konfigürasyonu (ASP.NET Identity'den extend edilen)
            ConfigureUser(builder);
        }

        /// <summary>
        /// Request entity yapılandırması
        /// </summary>
        /// <param name="builder">Model builder</param>
        private void ConfigureRequest(ModelBuilder builder)
        {
            builder.Entity<Request>(entity =>
            {
                // Primary key
                entity.HasKey(e => e.RequestId);

                // Required fields
                entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Message).IsRequired().HasMaxLength(2000);
                entity.Property(e => e.Status).IsRequired().HasMaxLength(50).HasDefaultValue("Bekliyor");
                entity.Property(e => e.CreatedById).IsRequired();
                entity.Property(e => e.CreateDate).HasDefaultValueSql("GETDATE()");
                entity.Property(e => e.Priority).HasDefaultValue(2);

                // Optional fields
                entity.Property(e => e.CancelReason).HasMaxLength(500);

                // Foreign key relationships
                entity.HasOne(e => e.CreatedBy)
                    .WithMany(u => u.CreatedRequests)
                    .HasForeignKey(e => e.CreatedById)
                    .OnDelete(DeleteBehavior.Restrict); // Kullanıcı silinirse talep silinmez

                entity.HasOne(e => e.AssignedTo)
                    .WithMany(u => u.AssignedRequests)
                    .HasForeignKey(e => e.AssignedToId)
                    .OnDelete(DeleteBehavior.SetNull); // Atanan kullanıcı silinirse null yapılır

                // Indexes - performans için
                entity.HasIndex(e => e.Status);
                entity.HasIndex(e => e.CreatedById);
                entity.HasIndex(e => e.AssignedToId);
                entity.HasIndex(e => e.CreateDate);
                entity.HasIndex(e => e.ExpirationDate);
                entity.HasIndex(e => e.Priority);
            });
        }

        /// <summary>
        /// RequestNote entity yapılandırması
        /// </summary>
        /// <param name="builder">Model builder</param>
        private void ConfigureRequestNote(ModelBuilder builder)
        {
            builder.Entity<RequestNote>(entity =>
            {
                // Primary key
                entity.HasKey(e => e.NoteId);

                // Required fields
                entity.Property(e => e.NoteText).IsRequired().HasMaxLength(1000);
                entity.Property(e => e.AddedById).IsRequired();
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETDATE()");
                entity.Property(e => e.NoteType).HasMaxLength(50).HasDefaultValue("Bilgi");
                entity.Property(e => e.IsPublic).HasDefaultValue(true);

                // Foreign key relationships
                entity.HasOne(e => e.Request)
                    .WithMany(r => r.RequestNotes)
                    .HasForeignKey(e => e.RequestId)
                    .OnDelete(DeleteBehavior.Cascade); // Talep silinirse notları da silinir

                entity.HasOne(e => e.AddedBy)
                    .WithMany(u => u.RequestNotes)
                    .HasForeignKey(e => e.AddedById)
                    .OnDelete(DeleteBehavior.Restrict); // Kullanıcı silinirse not silinmez

                // Indexes
                entity.HasIndex(e => e.RequestId);
                entity.HasIndex(e => e.AddedById);
                entity.HasIndex(e => e.CreatedAt);
            });
        }

        /// <summary>
        /// Notification entity yapılandırması
        /// </summary>
        /// <param name="builder">Model builder</param>
        private void ConfigureNotification(ModelBuilder builder)
        {
            builder.Entity<Notification>(entity =>
            {
                // Primary key
                entity.HasKey(e => e.NotificationId);

                // Required fields
                entity.Property(e => e.UserId).IsRequired();
                entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Message).IsRequired().HasMaxLength(500);
                entity.Property(e => e.NotificationType).HasMaxLength(50).HasDefaultValue("Info");
                entity.Property(e => e.IsRead).HasDefaultValue(false);
                entity.Property(e => e.IsActive).HasDefaultValue(true);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETDATE()");

                // Optional fields
                entity.Property(e => e.Link).HasMaxLength(500);

                // Foreign key relationships
                entity.HasOne(e => e.User)
                    .WithMany(u => u.Notifications)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade); // Kullanıcı silinirse bildirimleri de silinir

                entity.HasOne(e => e.RelatedRequest)
                    .WithMany()
                    .HasForeignKey(e => e.RelatedRequestId)
                    .OnDelete(DeleteBehavior.SetNull); // İlgili talep silinirse null yapılır

                // Indexes
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.IsRead);
                entity.HasIndex(e => e.CreatedAt);
                entity.HasIndex(e => e.IsActive);
            });
        }

        /// <summary>
        /// RequestAuditLog entity yapılandırması
        /// </summary>
        /// <param name="builder">Model builder</param>
        private void ConfigureRequestAuditLog(ModelBuilder builder)
        {
            builder.Entity<RequestAuditLog>(entity =>
            {
                // Primary Key
                entity.HasKey(e => e.LogId);

                // Properties
                entity.Property(e => e.UserId).IsRequired().HasMaxLength(450);
                entity.Property(e => e.ActionType).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Description).IsRequired().HasMaxLength(500);
                entity.Property(e => e.OldValue).HasMaxLength(2000);
                entity.Property(e => e.NewValue).HasMaxLength(2000);
                entity.Property(e => e.IpAddress).HasMaxLength(45);
                entity.Property(e => e.UserAgent).HasMaxLength(500);
                entity.Property(e => e.ActionDate).HasDefaultValueSql("GETDATE()");

                // Foreign Key Relationships
                entity.HasOne(e => e.Request)
                    .WithMany()
                    .HasForeignKey(e => e.RequestId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Indexes for performance
                entity.HasIndex(e => e.RequestId);
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.ActionType);
                entity.HasIndex(e => e.ActionDate);
                entity.HasIndex(e => new { e.RequestId, e.ActionDate });
            });
        }

        /// <summary>
        /// User entity yapılandırması (ASP.NET Identity extend)
        /// </summary>
        /// <param name="builder">Model builder</param>
        private void ConfigureUser(ModelBuilder builder)
        {
            builder.Entity<User>(entity =>
            {
                // Additional properties for extended User class
                entity.Property(e => e.FullName).IsRequired().HasMaxLength(100);
                entity.Property(e => e.UserRole).IsRequired().HasMaxLength(50).HasDefaultValue("Standard");
                entity.Property(e => e.IsActive).HasDefaultValue(true);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETDATE()");

                // Indexes
                entity.HasIndex(e => e.FullName);
                entity.HasIndex(e => e.UserRole);
                entity.HasIndex(e => e.IsActive);
                entity.HasIndex(e => e.CreatedAt);
            });
        }
    }
}
