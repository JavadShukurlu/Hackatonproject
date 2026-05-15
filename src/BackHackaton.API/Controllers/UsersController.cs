using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Application.Users.Commands;
using BackHackaton.Application.Users.DTOs;
using BackHackaton.Application.Users.Queries;

namespace BackHackaton.API.Controllers;

/// <summary>User management — profile, listing, roles</summary>
[Authorize]
public class UsersController : BaseController
{
    private readonly IMediator _mediator;
    private readonly ICurrentUserService _currentUser;

    public UsersController(IMediator mediator, ICurrentUserService currentUser)
    {
        _mediator = mediator;
        _currentUser = currentUser;
    }

    /// <summary>Get current authenticated user's profile</summary>
    [HttpGet("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMe(CancellationToken ct)
    {
        var result = await _mediator.Send(new GetUserByIdQuery(_currentUser.UserId!.Value), ct);
        return HandleResult(result);
    }

    /// <summary>Update current user's profile</summary>
    [HttpPut("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateProfile([FromForm] UpdateProfileRequest request, CancellationToken ct)
    {
        var avatarFile = Request.Form.Files.GetFile("avatar");
        var result = await _mediator.Send(new UpdateProfileCommand(
            _currentUser.UserId!.Value,
            request.FirstName, request.LastName, request.Bio, avatarFile), ct);
        return HandleResult(result);
    }

    /// <summary>Get user by ID (Admin only)</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _mediator.Send(new GetUserByIdQuery(id), ct);
        return HandleResult(result);
    }

    /// <summary>List all users with pagination and search (Admin only)</summary>
    [HttpGet]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        CancellationToken ct = default)
    {
        var result = await _mediator.Send(new GetUsersQuery(page, pageSize, search, null, isActive), ct);
        return HandleResult(result);
    }

    /// <summary>Update user role (Admin only)</summary>
    [HttpPatch("{id:guid}/role")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateRole(Guid id, [FromBody] UpdateRoleRequest request, CancellationToken ct)
    {
        var result = await _mediator.Send(new GetUserByIdQuery(id), ct);
        return HandleResult(result);
    }
}
