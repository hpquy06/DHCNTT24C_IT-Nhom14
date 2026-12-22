using LabDesk.Domain.Entities;
using LabDesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LabDesk.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(
        LabDeskDbContext context,
        Func<string, string>? hashPassword = null)
    {
        // Tự động tạo database và cập nhật migration mới nhất nếu chưa có
        await context.Database.MigrateAsync();

        // Hàm băm tạm nếu chưa truyền IPasswordHasher từ nhánh Auth
        hashPassword ??= password => $"SEED_HASH_{password}";

        // 1. Seed 3 tài khoản mẫu cho 3 vai trò (dùng constructor của User)
        if (!await context.Users.AnyAsync())
        {
            var users = new List<User>
            {
                new("admin", "Quản trị viên hệ thống", hashPassword("Admin@123"), UserRole.Admin),
                new("tech01", "Kỹ thuật viên 01", hashPassword("Tech@123"), UserRole.Technician),
                new("reporter01", "Người báo hỏng 01", hashPassword("Reporter@123"), UserRole.Reporter)
            };

            context.Users.AddRange(users);
            await context.SaveChangesAsync();
        }

        // 2. Seed vài phòng máy và máy tính mẫu (dùng constructor của LabRoom và Computer)
        if (!await context.LabRooms.AnyAsync())
        {
            var roomA1 = new LabRoom("A101", "Nhà A", 30);
            var roomB2 = new LabRoom("B202", "Nhà B", 40);

            context.LabRooms.AddRange(roomA1, roomB2);
            await context.SaveChangesAsync();

            context.Computers.AddRange(
                new Computer("A101-PC01", "Máy tính 01", "QR-A101-PC01", roomA1.Id),
                new Computer("A101-PC02", "Máy tính 02", "QR-A101-PC02", roomA1.Id),
                new Computer("B202-PC01", "Máy tính 01", "QR-B202-PC01", roomB2.Id)
            );

            await context.SaveChangesAsync();
        }
    }
}