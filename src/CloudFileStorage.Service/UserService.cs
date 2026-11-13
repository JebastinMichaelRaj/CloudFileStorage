using CloudFileStorage.Core.DTOs;
using CloudFileStorage.Core.Interfaces;
using CloudFileStorage.Core.Models;
using Microsoft.Extensions.Logging;

namespace CloudFileStorage.Service;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<UserService> _logger;

    public UserService(IUserRepository userRepository, IPasswordHasher passwordHasher, ILogger<UserService> logger)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task<(bool Success, string? Error, User? User)> RegisterAsync(RegisterRequest request)
    {
        var existingByUsername = await _userRepository.GetByUsernameAsync(request.Username);
        if (existingByUsername != null)
        {
            return (false, "That username is already taken.", null);
        }

        var hash = _passwordHasher.Hash(request.Password);

        try
        {
            var user = await _userRepository.CreateUserAsync(request.Username, request.Email, hash);
            if (user == null)
            {
                return (false, "Could not create the account. Please try again.", null);
            }
            _logger.LogInformation("New user registered: {Username}", user.Username);
            return (true, null, user);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Registration failed for {Username}", request.Username);
            return (false, "Username or email already exists.", null);
        }
    }

    public async Task<(bool Success, string? Error, User? User)> AuthenticateAsync(LoginRequest request)
    {
        var user = await _userRepository.FindByUsernameOrEmailAsync(request.UsernameOrEmail);
        if (user == null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            // Deliberately generic message: do not reveal whether the username exists
            return (false, "Invalid username/email or password.", null);
        }

        return (true, null, user);
    }

    public Task<User?> GetByIdAsync(int userId) => _userRepository.GetByIdAsync(userId);
}
