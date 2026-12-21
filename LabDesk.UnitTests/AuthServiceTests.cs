using LabDesk.Application.DTOs.Auth;
using LabDesk.Application.Interfaces;
using LabDesk.Application.Services;
using LabDesk.Domain.Entities;
using LabDesk.Domain.Enums;
using LabDesk.Infrastructure.Repositories;
using LabDesk.Infrastructure.Security;
using Xunit;

namespace LabDesk.UnitTests;

public class AuthServiceTests
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuthService _authService;

    public AuthServiceTests()
    {
        _userRepository = new InMemoryUserRepository();
        _passwordHasher = new PasswordHasher();
        var fakeJwt = new FakeJwtTokenGenerator();
        _authService = new AuthService(_userRepository, _passwordHasher, fakeJwt);
    }

    [Fact]
    public async Task Register_ValidData_HashesPasswordAndReturnsToken()
    {
        var request = new RegisterRequest
        {
            Username = "kiet06",
            FullName = "Mai Anh Kiet",
            Password = "Password123!",
            Role = UserRole.Reporter
        };

        var result = await _authService.RegisterAsync(request);
        var savedUser = await _userRepository.GetByUsernameAsync("kiet06");

        Assert.NotNull(savedUser);
        Assert.NotEqual("Password123!", savedUser.PasswordHash); // Đảm bảo không lưu mật khẩu gốc
        Assert.True(_passwordHasher.Verify("Password123!", savedUser.PasswordHash));
        Assert.Equal("fake-jwt-token", result.AccessToken);
        Assert.Equal("Reporter", result.Role);
    }

    [Fact]
    public async Task Register_DuplicateUsername_ThrowsInvalidOperationException()
    {
        var request = new RegisterRequest
        {
            Username = "kiet06",
            FullName = "Mai Anh Kiet",
            Password = "Password123!",
            Role = UserRole.Technician
        };

        await _authService.RegisterAsync(request);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _authService.RegisterAsync(request));
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsToken()
    {
        await _authService.RegisterAsync(new RegisterRequest
        {
            Username = "admin01",
            FullName = "Quan Tri Vien",
            Password = "AdminPassword!",
            Role = UserRole.Admin
        });

        var result = await _authService.LoginAsync(new LoginRequest
        {
            Username = "admin01",
            Password = "AdminPassword!"
        });

        Assert.Equal("fake-jwt-token", result.AccessToken);
        Assert.Equal("Admin", result.Role);
    }

    [Fact]
    public async Task Login_WrongPassword_ThrowsUnauthorizedAccessException()
    {
        await _authService.RegisterAsync(new RegisterRequest
        {
            Username = "user01",
            FullName = "Nguoi Dung",
            Password = "RightPassword",
            Role = UserRole.Reporter
        });

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _authService.LoginAsync(new LoginRequest
            {
                Username = "user01",
                Password = "WrongPassword"
            }));
    }

    private class FakeJwtTokenGenerator : IJwtTokenGenerator
    {
        public (string Token, DateTime ExpiresAt) GenerateToken(User user)
            => ("fake-jwt-token", DateTime.UtcNow.AddHours(1));
    }
}
