using MediatR;
using Microsoft.AspNetCore.Identity;
using BackHackaton.Application.Common.Models;
using BackHackaton.Application.Users.DTOs;
using BackHackaton.Domain.Entities;

namespace BackHackaton.Application.Users.Queries;

public record GetUserByIdQuery(Guid UserId) : IRequest<Result<UserDto>>;

public class GetUserByIdQueryHandler : IRequestHandler<GetUserByIdQuery, Result<UserDto>>
{
    private readonly UserManager<ApplicationUser> _userManager;

    public GetUserByIdQueryHandler(UserManager<ApplicationUser> userManager)
        => _userManager = userManager;

    public async Task<Result<UserDto>> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(request.UserId.ToString());
        if (user == null)
            return Result<UserDto>.NotFound("User not found.");

        return Result<UserDto>.Success(new UserDto(
            user.Id, user.FirstName, user.LastName, user.Email!, user.AvatarUrl, user.Bio,
            user.Role, user.IsActive, user.IsEmailVerified, user.TwoFactorEnabled,
            user.CreatedAt, user.LastLoginAt
        ));
    }
}
