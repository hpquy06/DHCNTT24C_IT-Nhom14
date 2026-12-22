using LabDesk.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LabDesk.Infrastructure.Persistence;

public class LabDeskDbContext : DbContext
{
    public LabDeskDbContext(DbContextOptions<LabDeskDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<LabRoom> LabRooms => Set<LabRoom>();
    public DbSet<Computer> Computers => Set<Computer>();
    public DbSet<RepairTicket> RepairTickets => Set<RepairTicket>();
    public DbSet<TicketHistory> TicketHistories => Set<TicketHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 1. Bảng User: Username bắt buộc và KHÔNG ĐƯỢC TRÙNG
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Username).IsRequired().HasMaxLength(50);
            entity.HasIndex(u => u.Username).IsUnique();
            entity.Property(u => u.FullName).IsRequired().HasMaxLength(100);
            entity.Property(u => u.PasswordHash).IsRequired();
        });

        // 2. Bảng LabRoom: Dùng RoomCode, Building, Capacity
        modelBuilder.Entity<LabRoom>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.RoomCode).IsRequired().HasMaxLength(50);
            entity.HasIndex(r => r.RoomCode).IsUnique();
            entity.Property(r => r.Building).IsRequired().HasMaxLength(100);
        });

        // 3. Bảng Computer: AssetCode và QrToken KHÔNG ĐƯỢC TRÙNG
        modelBuilder.Entity<Computer>(entity =>
        {
            entity.HasKey(c => c.Id);

            entity.Property(c => c.AssetCode).IsRequired().HasMaxLength(50);
            entity.HasIndex(c => c.AssetCode).IsUnique();

            entity.Property(c => c.QrToken).IsRequired().HasMaxLength(100);
            entity.HasIndex(c => c.QrToken).IsUnique();

            // Quan hệ: 1 LabRoom có nhiều Computer (chỉ dùng khóa ngoại LabRoomId)
            entity.HasOne<LabRoom>()
                  .WithMany()
                  .HasForeignKey(c => c.LabRoomId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // 4. Bảng RepairTicket: Quan hệ với Computer, Reporter và Technician
        modelBuilder.Entity<RepairTicket>(entity =>
        {
            entity.HasKey(t => t.Id);

            entity.HasOne<Computer>()
                  .WithMany()
                  .HasForeignKey(t => t.ComputerId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<User>()
                  .WithMany()
                  .HasForeignKey(t => t.ReporterId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<User>()
                  .WithMany()
                  .HasForeignKey(t => t.TechnicianId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // 5. Bảng TicketHistory: 1 RepairTicket có nhiều dòng lịch sử
        modelBuilder.Entity<TicketHistory>(entity =>
        {
            entity.HasKey(h => h.Id);

            entity.HasOne<RepairTicket>()
                  .WithMany(t => t.Histories)
                  .HasForeignKey(h => h.RepairTicketId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}