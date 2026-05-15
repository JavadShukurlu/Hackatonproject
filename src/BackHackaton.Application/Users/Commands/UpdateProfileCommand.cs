using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Application.Common.Models;
using BackHackaton.Application.Users.DTOs;
using BackHackaton.Domain.Entities;
using BackHackaton.Domain.Enums;

namespace BackHackaton.Application.Users.Commands;

public record UpdateProfileCommand(
    Guid UserId,
    string? FirstName,
    string? LastName,
    string? Bio,
    IFormFile? Avatar
) : IRequest<Result<UserDto>>;

public class UpdateProfileCommandHandler : IRequestHandler<UpdateProfileCommand, Result<UserDto>>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IFileService _fileService;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateProfileCommandHandler(UserManager<ApplicationUser> userManager, IFileService fileService, IUnitOfWork unitOfWork)
    {
        _userManager = userManager;
        _fileService = fileService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<UserDto>> Handle(UpdateProfileCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(request.UserId.ToString());
        if (user == null) return Result<UserDto>.NotFound();

        if (!string.IsNullOrWhiteSpace(request.FirstName)) user.FirstName = request.FirstName;
        if (!string.IsNullOrWhiteSpace(request.LastName)) user.LastName = request.LastName;
        if (request.Bio != null) user.Bio = request.Bio;

        if (request.Avatar != null)
        {
            var allowedTypes = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            if (!_fileService.IsValidFileType(request.Avatar, allowedTypes))
                return Result<UserDto>.Failure("Invalid file type. Allowed: jpg, jpeg, png, webp.");
            if (!_fileService.IsValidFileSize(request.Avatar, 5 * 1024 * 1024))
                return Result<UserDto>.Failure("File size exceeds 5MB.");

            var avatarUrl = await _fileService.UploadAsync(request.Avatar, "avatars", cancellationToken);
            user.AvatarUrl = avatarUrl;
        }

        user.UpdatedAt = DateTime.UtcNow;
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return Result<UserDto>.Failure(result.Errors.Select(e => e.Description).ToList());

        await _unitOfWork.ActivityLogs.AddAsync(new ActivityLog
        {
            UserId = user.Id,
            ActivityType = ActivityType.ProfileUpdated,
            Description = "Profile updated"
        }, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<UserDto>.Success(new UserDto(
            user.Id, user.FirstName, user.LastName, user.Email!, user.AvatarUrl, user.Bio,
            user.Role, user.IsActive, user.IsEmailVerified, user.TwoFactorEnabled,
            user.CreatedAt, user.LastLoginAt
        ));
    }
}
