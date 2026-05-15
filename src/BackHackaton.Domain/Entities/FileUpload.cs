using BackHackaton.Domain.Common;

namespace BackHackaton.Domain.Entities;

public class FileUpload : BaseEntity
{
    public string OriginalName { get; set; } = string.Empty;
    public string StoredName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeInBytes { get; set; }
    public string Url { get; set; } = string.Empty;
    public string? Folder { get; set; }
    public bool IsPublic { get; set; } = true;

    public Guid UploadedById { get; set; }
    public ApplicationUser UploadedBy { get; set; } = null!;
}
