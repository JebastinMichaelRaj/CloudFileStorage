namespace CloudFileStorage.Core.Models;

public class FileItem
{
    public Guid FileId { get; set; }
    public int OwnerUserId { get; set; }
    public string BlobName { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime UploadedAtUtc { get; set; }
    public bool IsDeleted { get; set; }

    // Populated only when returned from "shared with me" queries
    public string? OwnerUsername { get; set; }
}
