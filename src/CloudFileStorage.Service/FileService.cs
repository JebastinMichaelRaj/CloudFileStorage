using CloudFileStorage.Core.DTOs;
using CloudFileStorage.Core.Interfaces;
using CloudFileStorage.Core.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CloudFileStorage.Service;

public class FileService : IFileService
{
    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/png", "image/jpeg", "image/gif", "image/webp",
        "application/pdf",
        "text/plain", "text/csv",
        "application/msword",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "application/vnd.ms-excel",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        "application/zip",
        "application/json"
    };

    private readonly IFileRepository _fileRepository;
    private readonly IBlobStorageService _blobStorageService;
    private readonly IUserRepository _userRepository;
    private readonly ILogger<FileService> _logger;
    private readonly long _maxFileSizeBytes;

    public FileService(
        IFileRepository fileRepository,
        IBlobStorageService blobStorageService,
        IUserRepository userRepository,
        IConfiguration configuration,
        ILogger<FileService> logger)
    {
        _fileRepository = fileRepository;
        _blobStorageService = blobStorageService;
        _userRepository = userRepository;
        _logger = logger;
        _maxFileSizeBytes = configuration.GetValue<long?>("FileUpload:MaxSizeBytes") ?? 52_428_800; // 50 MB default
    }

    public async Task<(bool Success, string? Error, FileItem? File)> UploadAsync(
        int ownerUserId, string originalFileName, string contentType, long sizeBytes, Stream content)
    {
        if (sizeBytes <= 0)
        {
            return (false, "The file is empty.", null);
        }
        if (sizeBytes > _maxFileSizeBytes)
        {
            return (false, $"File exceeds the maximum allowed size of {_maxFileSizeBytes / (1024 * 1024)} MB.", null);
        }
        if (!AllowedContentTypes.Contains(contentType))
        {
            return (false, $"File type '{contentType}' is not allowed.", null);
        }

        var extension = Path.GetExtension(originalFileName);
        var blobName = $"{Guid.NewGuid():N}{extension}";

        try
        {
            await _blobStorageService.UploadAsync(blobName, content, contentType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Blob upload failed for {OriginalFileName}", originalFileName);
            return (false, "Upload to storage failed. Please try again.", null);
        }

        var fileRecord = await _fileRepository.CreateFileAsync(ownerUserId, blobName, originalFileName, contentType, sizeBytes);
        if (fileRecord == null)
        {
            // Roll back the orphaned blob if the metadata write failed
            await _blobStorageService.DeleteAsync(blobName);
            return (false, "Could not save file metadata. Please try again.", null);
        }

        _logger.LogInformation("User {UserId} uploaded file {FileId} ({OriginalFileName})",
            ownerUserId, fileRecord.FileId, originalFileName);
        return (true, null, fileRecord);
    }

    public async Task<IReadOnlyList<FileListItemDto>> GetMyFilesAsync(int userId)
    {
        var files = await _fileRepository.GetByOwnerAsync(userId);
        return files.Select(f => new FileListItemDto
        {
            FileId = f.FileId,
            OriginalFileName = f.OriginalFileName,
            ContentType = f.ContentType,
            SizeBytes = f.SizeBytes,
            UploadedAtUtc = f.UploadedAtUtc,
            IsOwnedByCurrentUser = true
        }).ToList();
    }

    public async Task<IReadOnlyList<FileListItemDto>> GetSharedWithMeAsync(int userId)
    {
        var files = await _fileRepository.GetSharedWithUserAsync(userId);
        return files.Select(f => new FileListItemDto
        {
            FileId = f.FileId,
            OriginalFileName = f.OriginalFileName,
            ContentType = f.ContentType,
            SizeBytes = f.SizeBytes,
            UploadedAtUtc = f.UploadedAtUtc,
            IsOwnedByCurrentUser = false,
            OwnerUsername = f.OwnerUsername
        }).ToList();
    }

    public async Task<(bool Authorized, FileItem? File)> GetFileForDownloadAsync(Guid fileId, int requestingUserId)
    {
        var file = await _fileRepository.GetByIdAsync(fileId);
        if (file == null)
        {
            return (false, null);
        }

        var hasAccess = await _fileRepository.CheckAccessAsync(fileId, requestingUserId);
        return (hasAccess, hasAccess ? file : null);
    }

    public Task<Stream> DownloadStreamAsync(string blobName) => _blobStorageService.DownloadAsync(blobName);

    public async Task<string?> GetSasDownloadUrlAsync(Guid fileId, int requestingUserId)
    {
        var (authorized, file) = await GetFileForDownloadAsync(fileId, requestingUserId);
        if (!authorized || file == null)
        {
            return null;
        }

        // Short-lived SAS URL: valid for 15 minutes
        return _blobStorageService.GenerateReadSasUrl(file.BlobName, TimeSpan.FromMinutes(15));
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(Guid fileId, int ownerUserId)
    {
        var file = await _fileRepository.GetByIdAsync(fileId);
        if (file == null || file.OwnerUserId != ownerUserId)
        {
            return (false, "File not found or you do not have permission to delete it.");
        }

        var deleted = await _fileRepository.DeleteFileAsync(fileId, ownerUserId);
        if (!deleted)
        {
            return (false, "Could not delete the file.");
        }

        await _blobStorageService.DeleteAsync(file.BlobName);
        _logger.LogInformation("User {UserId} deleted file {FileId}", ownerUserId, fileId);
        return (true, null);
    }
}
