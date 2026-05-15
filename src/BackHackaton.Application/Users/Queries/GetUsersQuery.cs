using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using BackHackaton.Application.Common.Models;
using BackHackaton.Application.Users.DTOs;
using BackHackaton.Domain.Entities;

namespace BackHackaton.Application.Users.Queries;

public record GetUsersQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? SearchTerm = null,
    string? Role = null,
    bool? IsActive = null
) : IRequest<Result<PagedResult<UserDto>>>;

public class GetUsersQueryHandler : IRequestHandler<GetUsersQuery, Result<PagedResult<UserDto>>>
{
    private readonly UserManager<ApplicationUser> _userManager;

    public GetUsersQueryHandler(UserManager<ApplicationUser> userManager)
        => _userManager = userManager;

    public async Task<Result<PagedResult<UserDto>>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        var query = _userManager.Users.AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.ToLower();
            query = query.Where(u =>
                u.FirstName.ToLower().Contains(term) ||
                u.LastName.ToLower().Contains(term) ||
                u.Email!.ToLower().Contains(term));
        }

        if (request.IsActive.HasValue)
            query = query.Where(u => u.IsActive == request.IsActive.Value);

        var totalCount = await query.CountAsync(cancellationToken);

        var users = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var dtos = users.Select(u => new UserDto(
            u.Id, u.FirstName, u.LastName, u.Email!, u.AvatarUrl, u.Bio,
            u.Role, u.IsActive, u.IsEmailVerified, u.TwoFactorEnabled,
            u.CreatedAt, u.LastLoginAt
        ));

        return Result<PagedResult<UserDto>>.Success(
            PagedResult<UserDto>.Create(dtos, totalCount, request.PageNumber, request.PageSize));
    }
}
