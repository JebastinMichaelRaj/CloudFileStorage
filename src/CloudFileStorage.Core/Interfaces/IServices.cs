using CloudFileStorage.Core.DTOs;
using CloudFileStorage.Core.Models;

namespace CloudFileStorage.Core.Interfaces;

public interface IPasswordHasher
{
    string Hash(string plainTextPassword);
    bool Verify(string plainTextPassword, string hash);
}

public interface IUserService
{
    Task<(bool Success, string? Error, User? User)> RegisterAsync(RegisterRequest request);
    Task<(bool Success, string? Error, User? User)> AuthenticateAsync(LoginRequest request);
    Task<User?> GetByIdAsync(int userId);
}

public interface IBlobStorageService
{
    Task<string> UploadAsync(string blobName, Stream content, string contentType);
    Task<Stream> DownloadAsync(string blobName);
    Task DeleteAsync(string blobName);
    string GenerateReadSasUrl(string blobName, TimeSpan validFor);
}

public interface IFileService
{
    Task<(bool Success, string? Error, FileItem? File)> UploadAsync(
        int ownerUserId, string originalFileName, string contentType, long sizeBytes, Stream content);
    Task<IReadOnlyList<FileListItemDto>> GetMyFilesAsync(int userId);
    Task<IReadOnlyList<FileListItemDto>> GetSharedWithMeAsync(int userId);
    Task<(bool Authorized, FileItem? File)> GetFileForDownloadAsync(Guid fileId, int requestingUserId);
    Task<Stream> DownloadStreamAsync(string blobName);
    Task<string?> GetSasDownloadUrlAsync(Guid fileId, int requestingUserId);
    Task<(bool Success, string? Error)> DeleteAsync(Guid fileId, int ownerUserId);
}

public interface IShareService
{
    Task<(bool Success, string? Error)> ShareFileAsync(Guid fileId, int ownerUserId, string targetUsernameOrEmail);
    Task<(bool Success, string? Error)> RevokeShareAsync(Guid fileId, int ownerUserId, int sharedWithUserId);
    Task<IReadOnlyList<FileShare>> GetSharesForFileAsync(Guid fileId, int requestingOwnerId, IFileRepository fileRepository);
}
