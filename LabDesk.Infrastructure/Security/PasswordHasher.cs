using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;
using LabDesk.Application.Interfaces;

namespace LabDesk.Infrastructure.Security;

public class PasswordHasher : IPasswordHasher
{
    private const int SaltSize = 16;       // 16 byte = 128 bit
    private const int HashSize = 32;       // 32 byte = 256 bit
    private const int Iterations = 3;      // Số vòng lặp (t)
    private const int MemorySize = 65536;  // 64 MB RAM (65536 KB)
    private const int DegreeOfParallelism = 1;

    public string Hash(string password)
    {
        // 1. Tạo Salt ngẫu nhiên cho từng mật khẩu
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);

        // 2. Băm mật khẩu bằng Argon2id
        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            DegreeOfParallelism = DegreeOfParallelism,
            Iterations = Iterations,
            MemorySize = MemorySize
        };

        byte[] hash = argon2.GetBytes(HashSize);

        // 3. Lưu theo định dạng: salt:hash
        return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
    }

    public bool Verify(string password, string passwordHash)
    {
        var parts = passwordHash.Split(':');
        if (parts.Length != 2)
        {
            return false;
        }

        byte[] salt = Convert.FromBase64String(parts[0]);
        byte[] expectedHash = Convert.FromBase64String(parts[1]);

        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            DegreeOfParallelism = DegreeOfParallelism,
            Iterations = Iterations,
            MemorySize = MemorySize
        };

        byte[] actualHash = argon2.GetBytes(HashSize);

        // So sánh an toàn chống timing attack
        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }
}
