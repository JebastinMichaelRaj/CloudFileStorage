using CloudFileStorage.Core.Interfaces;

namespace CloudFileStorage.Service;

/// <summary>
/// Wraps BCrypt.Net-Next. BCrypt automatically generates and stores a
/// per-password salt inside the returned hash string, so no separate
/// salt column is required.
/// </summary>
public class BCryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 12;

    public string Hash(string plainTextPassword) =>
        BCrypt.Net.BCrypt.HashPassword(plainTextPassword, workFactor: WorkFactor);

    public bool Verify(string plainTextPassword, string hash) =>
        BCrypt.Net.BCrypt.Verify(plainTextPassword, hash);
}
