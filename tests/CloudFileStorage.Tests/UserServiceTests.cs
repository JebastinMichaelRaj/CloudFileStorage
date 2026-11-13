using CloudFileStorage.Core.DTOs;
using CloudFileStorage.Core.Interfaces;
using CloudFileStorage.Core.Models;
using CloudFileStorage.Service;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace CloudFileStorage.Tests;

public class UserServiceTests
{
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly UserService _sut;

    public UserServiceTests()
    {
        _sut = new UserService(_userRepo.Object, _hasher.Object, NullLogger<UserService>.Instance);
    }

    [Fact]
    public async Task RegisterAsync_WhenUsernameTaken_ReturnsFailure()
    {
        _userRepo.Setup(r => r.GetByUsernameAsync("alice"))
            .ReturnsAsync(new User { UserId = 1, Username = "alice" });

        var result = await _sut.RegisterAsync(new RegisterRequest
        {
            Username = "alice",
            Email = "alice@example.com",
            Password = "Password123",
            ConfirmPassword = "Password123"
        });

        Assert.False(result.Success);
        Assert.Contains("already taken", result.Error);
    }

    [Fact]
    public async Task RegisterAsync_WhenUsernameFree_HashesPasswordAndCreatesUser()
    {
        _userRepo.Setup(r => r.GetByUsernameAsync("bob")).ReturnsAsync((User?)null);
        _hasher.Setup(h => h.Hash("Password123")).Returns("hashed-value");
        _userRepo.Setup(r => r.CreateUserAsync("bob", "bob@example.com", "hashed-value"))
            .ReturnsAsync(new User { UserId = 2, Username = "bob", Email = "bob@example.com" });

        var result = await _sut.RegisterAsync(new RegisterRequest
        {
            Username = "bob",
            Email = "bob@example.com",
            Password = "Password123",
            ConfirmPassword = "Password123"
        });

        Assert.True(result.Success);
        Assert.Equal("bob", result.User!.Username);
        _hasher.Verify(h => h.Hash("Password123"), Times.Once);
    }

    [Fact]
    public async Task AuthenticateAsync_WithWrongPassword_ReturnsGenericError()
    {
        _userRepo.Setup(r => r.FindByUsernameOrEmailAsync("bob"))
            .ReturnsAsync(new User { UserId = 2, Username = "bob", PasswordHash = "hashed" });
        _hasher.Setup(h => h.Verify("wrong", "hashed")).Returns(false);

        var result = await _sut.AuthenticateAsync(new LoginRequest { UsernameOrEmail = "bob", Password = "wrong" });

        Assert.False(result.Success);
        Assert.Equal("Invalid username/email or password.", result.Error);
    }

    [Fact]
    public async Task AuthenticateAsync_WithUnknownUser_DoesNotRevealWhichFieldWasWrong()
    {
        _userRepo.Setup(r => r.FindByUsernameOrEmailAsync("ghost")).ReturnsAsync((User?)null);

        var result = await _sut.AuthenticateAsync(new LoginRequest { UsernameOrEmail = "ghost", Password = "x" });

        Assert.False(result.Success);
        Assert.Equal("Invalid username/email or password.", result.Error);
    }
}
