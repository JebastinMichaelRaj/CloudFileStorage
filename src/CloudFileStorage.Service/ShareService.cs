using CloudFileStorage.Core.Interfaces;
using CloudFileStorage.Core.Models;
using Microsoft.Extensions.Logging;

namespace CloudFileStorage.Service;

public class ShareService : IShareService
{
    private readonly IShareRepository _shareRepository;
    private readonly IFileRepository _fileRepository;
    private readonly IUserRepository _userRepository;
    private readonly ILogger<ShareService> _logger;

    public ShareService(
        IShareRepository shareRepository,
        IFileRepository fileRepository,
        IUserRepository userRepository,
        ILogger<ShareService> logger)
    {
        _shareRepository = shareRepository;
        _fileRepository = fileRepository;
        _userRepository = userRepository;
        _logger = logger;
    }

    public async Task<(bool Success, string? Error)> ShareFileAsync(Guid fileId, int ownerUserId, string targetUsernameOrEmail)
    {
        var file = await _fileRepository.GetByIdAsync(fileId);
        if (file == null || file.OwnerUserId != ownerUserId)
        {
            return (false, "File not found or you do not own it.");
        }

        var targetUser = await _userRepository.FindByUsernameOrEmailAsync(targetUsernameOrEmail);
        if (targetUser == null)
        {
            return (false, "No registered user matches that username or email.");
        }
        if (targetUser.UserId == ownerUserId)
        {
            return (false, "You cannot share a file with yourself.");
        }

        var share = await _shareRepository.CreateShareAsync(fileId, targetUser.UserId, ownerUserId);
        if (share == null)
        {
            return (false, "Could not create the share.");
        }

        _logger.LogInformation("File {FileId} shared by {OwnerId} with {TargetUserId}", fileId, ownerUserId, targetUser.UserId);
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> RevokeShareAsync(Guid fileId, int ownerUserId, int sharedWithUserId)
    {
        var file = await _fileRepository.GetByIdAsync(fileId);
        if (file == null || file.OwnerUserId != ownerUserId)
        {
            return (false, "File not found or you do not own it.");
        }

        var revoked = await _shareRepository.RevokeShareAsync(fileId, sharedWithUserId, ownerUserId);
        if (!revoked)
        {
            return (false, "No active share found to revoke.");
        }

        _logger.LogInformation("File {FileId} share revoked by {OwnerId} for user {SharedWithUserId}", fileId, ownerUserId, sharedWithUserId);
        return (true, null);
    }

    public async Task<IReadOnlyList<FileShare>> GetSharesForFileAsync(Guid fileId, int requestingOwnerId, IFileRepository fileRepository)
    {
        var file = await fileRepository.GetByIdAsync(fileId);
        if (file == null || file.OwnerUserId != requestingOwnerId)
        {
            return Array.Empty<FileShare>();
        }
        return await _shareRepository.GetSharesForFileAsync(fileId);
    }
}
