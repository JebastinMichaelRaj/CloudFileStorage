using CloudFileStorage.Core.Models;

namespace CloudFileStorage.Core.Interfaces;

public interface IUserRepository
{
    Task<User?> CreateUserAsync(string username, string email, string passwordHash);
    Task<User?> GetByUsernameAsync(string username);
    Task<User?> GetByIdAsync(int userId);
    Task<User?> FindByUsernameOrEmailAsync(string usernameOrEmail);
}

public interface IFileRepository
{
    Task<FileItem?> CreateFileAsync(int ownerUserId, string blobName, string originalFileName,
        string contentType, long sizeBytes);
    Task<FileItem?> GetByIdAsync(Guid fileId);
    Task<IReadOnlyList<FileItem>> GetByOwnerAsync(int ownerUserId);
    Task<IReadOnlyList<FileItem>> GetSharedWithUserAsync(int userId);
    Task<bool> DeleteFileAsync(Guid fileId, int ownerUserId);
    Task<bool> CheckAccessAsync(Guid fileId, int userId);
}

public interface IShareRepository
{
    Task<FileShare?> CreateShareAsync(Guid fileId, int sharedWithUserId, int sharedByUserId);
    Task<bool> RevokeShareAsync(Guid fileId, int sharedWithUserId, int requestingUserId);
    Task<IReadOnlyList<FileShare>> GetSharesForFileAsync(Guid fileId);
}
