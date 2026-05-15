using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Infrastructure.Settings;

namespace BackHackaton.Infrastructure.Services;

public class FileService : IFileService
{
    private readonly FileSettings _settings;
    private readonly ILogger<FileService> _logger;

    public FileService(IOptions<FileSettings> settings, ILogger<FileService> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<string> UploadAsync(IFormFile file, string folder = "uploads", CancellationToken cancellationToken = default)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var storedName = $"{Guid.NewGuid()}{extension}";
        var folderPath = Path.Combine(_settings.UploadPath, folder);

        if (!Directory.Exists(folderPath))
            Directory.CreateDirectory(folderPath);

        var filePath = Path.Combine(folderPath, storedName);

        await using var stream = new FileStream(filePath, FileMode.Create);
        await file.CopyToAsync(stream, cancellationToken);

        _logger.LogInformation("File uploaded: {FilePath}", filePath);
        return Path.Combine(folder, storedName).Replace("\\", "/");
    }

    public Task<bool> DeleteAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var fullPath = Path.Combine(_settings.UploadPath, filePath);
        if (!File.Exists(fullPath)) return Task.FromResult(false);

        File.Delete(fullPath);
        _logger.LogInformation("File deleted: {FilePath}", fullPath);
        return Task.FromResult(true);
    }

    public async Task<byte[]> DownloadAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var fullPath = Path.Combine(_settings.UploadPath, filePath);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException($"File not found: {filePath}");

        return await File.ReadAllBytesAsync(fullPath, cancellationToken);
    }

    public string GetPublicUrl(string filePath)
        => $"{_settings.BaseUrl.TrimEnd('/')}/{filePath.Replace("\\", "/")}";

    public bool IsValidFileType(IFormFile file, string[] allowedExtensions)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        return allowedExtensions.Contains(extension);
    }

    public bool IsValidFileSize(IFormFile file, long maxSizeInBytes)
        => file.Length <= maxSizeInBytes;
}
