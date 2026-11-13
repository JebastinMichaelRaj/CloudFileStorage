namespace CloudFileStorage.Core.Models;

public class FileShare
{
    public int ShareId { get; set; }
    public Guid FileId { get; set; }
    public int SharedWithUserId { get; set; }
    public string? SharedWithUsername { get; set; }
    public string? SharedWithEmail { get; set; }
    public DateTime SharedAtUtc { get; set; }
}
