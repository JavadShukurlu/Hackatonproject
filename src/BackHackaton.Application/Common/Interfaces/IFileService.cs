using Microsoft.AspNetCore.Http;

namespace BackHackaton.Application.Common.Interfaces;

public interface IFileService
{
    Task<string> UploadAsync(IFormFile file, string folder = "uploads", CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(string filePath, CancellationToken cancellationToken = default);
    Task<byte[]> DownloadAsync(string filePath, CancellationToken cancellationToken = default);
    string GetPublicUrl(string filePath);
    bool IsValidFileType(IFormFile file, string[] allowedExtensions);
    bool IsValidFileSize(IFormFile file, long maxSizeInBytes);
}
