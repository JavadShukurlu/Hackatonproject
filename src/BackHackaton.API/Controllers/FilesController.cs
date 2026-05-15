using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Application.Common.Models;
using BackHackaton.Domain.Entities;

namespace BackHackaton.API.Controllers;

/// <summary>File upload and download</summary>
[Authorize]
public class FilesController : BaseController
{
    private readonly IFileService _fileService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;

    public FilesController(IFileService fileService, IUnitOfWork unitOfWork, ICurrentUserService currentUser)
    {
        _fileService = fileService;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>Upload a file</summary>
    [HttpPost("upload")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload(IFormFile file, [FromQuery] string folder = "uploads", CancellationToken ct = default)
    {
        if (file == null || file.Length == 0)
            return BadRequest(ApiResponse.Fail("No file provided."));

        var allowedExt = new[] { ".jpg", ".jpeg", ".png", ".pdf", ".docx", ".xlsx", ".txt", ".zip" };
        if (!_fileService.IsValidFileType(file, allowedExt))
            return BadRequest(ApiResponse.Fail($"File type not allowed. Allowed: {string.Join(", ", allowedExt)}"));

        if (!_fileService.IsValidFileSize(file, 10 * 1024 * 1024))
            return BadRequest(ApiResponse.Fail("File size exceeds 10 MB limit."));

        var storedPath = await _fileService.UploadAsync(file, folder, ct);
        var publicUrl = _fileService.GetPublicUrl(storedPath);

        var record = new FileUpload
        {
            OriginalName = file.FileName,
            StoredName = Path.GetFileName(storedPath),
            ContentType = file.ContentType,
            SizeInBytes = file.Length,
            Url = publicUrl,
            Folder = folder,
            UploadedById = _currentUser.UserId!.Value
        };

        await _unitOfWork.FileUploads.AddAsync(record, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(Download), new { id = record.Id },
            ApiResponse<object>.Ok(new { record.Id, record.OriginalName, Url = publicUrl, record.SizeInBytes, record.CreatedAt }));
    }

    /// <summary>Download a file by record ID</summary>
    [HttpGet("{id:guid}/download")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var record = await _unitOfWork.FileUploads.GetByIdAsync(id, ct);
        if (record == null) return NotFound(ApiResponse.Fail("File not found."));

        var bytes = await _fileService.DownloadAsync($"{record.Folder}/{record.StoredName}", ct);
        return File(bytes, record.ContentType, record.OriginalName);
    }

    /// <summary>List files uploaded by the current user</summary>
    [HttpGet("my")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyFiles([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        var userId = _currentUser.UserId!.Value;
        var paged = await _unitOfWork.FileUploads.GetPagedAsync(
            page, pageSize,
            filter: f => f.UploadedById == userId,
            orderBy: q => q.OrderByDescending(f => f.CreatedAt),
            cancellationToken: ct);
        return Ok(ApiResponse<object>.Ok(paged));
    }

    /// <summary>Delete a file</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var record = await _unitOfWork.FileUploads.GetByIdAsync(id, ct);
        if (record == null) return NotFound(ApiResponse.Fail("File not found."));

        if (record.UploadedById != _currentUser.UserId!.Value && _currentUser.Role != "Admin")
            return StatusCode(403, ApiResponse.Fail("You do not own this file."));

        await _fileService.DeleteAsync($"{record.Folder}/{record.StoredName}", ct);
        _unitOfWork.FileUploads.Remove(record);
        await _unitOfWork.SaveChangesAsync(ct);

        return Ok(ApiResponse.Ok("File deleted."));
    }
}
