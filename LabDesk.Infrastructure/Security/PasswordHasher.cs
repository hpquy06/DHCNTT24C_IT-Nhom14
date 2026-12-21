using System.Security.Cryptography;
using System.Text;
using LabDesk.Application.Interfaces;

namespace LabDesk.Infrastructure.Security;

public class PasswordHasher : IPasswordHasher
{
    public string Hash(string password)
    {
        // 1. Tạo Salt ngẫu nhiên 16 byte cho từng mật khẩu
        byte[] saltBytes = RandomNumberGenerator.GetBytes(16);
        string saltBase64 = Convert.ToBase64String(saltBytes);

        // 2. Ghép Salt + Password rồi băm bằng SHA-256
        byte[] inputBytes = Encoding.UTF8.GetBytes(saltBase64 + password);
        byte[] hashBytes = SHA256.HashData(inputBytes);
        string hashBase64 = Convert.ToBase64String(hashBytes);

        // 3. Lưu theo định dạng: salt:hash để khi đăng nhập lấy lại đúng Salt cũ
        return $"{saltBase64}:{hashBase64}";
    }

    public bool Verify(string password, string passwordHash)
    {
        // Tách chuỗi lưu trong DB thành 2 phần: Salt và Hash gốc
        var parts = passwordHash.Split(':');
        if (parts.Length != 2)
        {
            return false;
        }

        string saltBase64 = parts[0];
        string expectedHashBase64 = parts[1];

        // Ghép lại Salt cũ với mật khẩu người dùng vừa nhập rồi băm SHA-256
        byte[] inputBytes = Encoding.UTF8.GetBytes(saltBase64 + password);
        byte[] actualHashBytes = SHA256.HashData(inputBytes);
        byte[] expectedHashBytes = Convert.FromBase64String(expectedHashBase64);

        // So sánh an toàn chống timing attack
        return CryptographicOperations.FixedTimeEquals(actualHashBytes, expectedHashBytes);
    }
}
