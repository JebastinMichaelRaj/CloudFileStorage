namespace CloudFileStorage.Core.DTOs;

public class FileListItemDto
{
    public Guid FileId { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime UploadedAtUtc { get; set; }
    public bool IsOwnedByCurrentUser { get; set; }
    public string? OwnerUsername { get; set; }
}

public class ShareFileRequest
{
    public Guid FileId { get; set; }
    public string UsernameOrEmail { get; set; } = string.Empty;
}

public class RevokeShareRequest
{
    public Guid FileId { get; set; }
    public int SharedWithUserId { get; set; }
}
