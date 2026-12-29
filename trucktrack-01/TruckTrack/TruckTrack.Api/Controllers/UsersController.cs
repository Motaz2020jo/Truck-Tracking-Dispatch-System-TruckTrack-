using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TruckTrack.Core.DTOs.Users;
using TruckTrack.Core.Service;
using TruckTrack.Core.Exceptions;

namespace TruckTrack.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IAuditLogService _auditLogService;

    public UsersController(IUserService userService, IAuditLogService auditLogService)
    {
        _userService = userService;
        _auditLogService = auditLogService;
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UserResponseDto>>> GetUsers(
        [FromQuery] string? search,
        [FromQuery] string? role,
        [FromQuery] bool? isActive,
        CancellationToken cancellationToken)
    {
        var users = await _userService.GetUsersAsync(search, role, isActive, cancellationToken);
        return Ok(users);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<UserResponseDto>> CreateUser(
        [FromBody] CreateUserDto dto,
        CancellationToken cancellationToken)
    {
        var createdUser = await _userService.CreateUserAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(CreateUser), new { id = createdUser.Id }, createdUser);
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}/role")]
    public async Task<ActionResult<UserResponseDto>> ChangeUserRole(
        int id,
        [FromBody] ChangeUserRoleRequestDto dto,
        CancellationToken cancellationToken)
    {
        var adminUserId = GetCurrentUserId();
        var updated = await _userService.ChangeUserRoleAsync(id, dto.RoleId, adminUserId, cancellationToken);
        await _auditLogService.RecordAsync(adminUserId, "RoleChanged", "User", id, $"RoleId: {dto.RoleId}", cancellationToken);
        return Ok(updated);
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<UserResponseDto>> SetUserActiveStatus(
        int id,
        [FromBody] SetUserStatusRequestDto dto,
        CancellationToken cancellationToken)
    {
        var adminUserId = GetCurrentUserId();
        var updated = await _userService.SetUserActiveStatusAsync(id, dto.IsActive, adminUserId, cancellationToken);
        await _auditLogService.RecordAsync(adminUserId, dto.IsActive ? "AccountActivated" : "AccountDeactivated", "User", id, null, cancellationToken);
        return Ok(updated);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserProfileResponseDto>> GetMyProfile(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var profile = await _userService.GetProfileAsync(userId, cancellationToken);
        return Ok(profile);
    }

    [Authorize]
    [HttpPut("me")]
    public async Task<ActionResult<UserProfileResponseDto>> UpdateMyProfile(
        [FromBody] UpdateProfileRequestDto dto,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var updated = await _userService.UpdateProfileAsync(userId, dto, cancellationToken);
        return Ok(updated);
    }

    [Authorize]
    [HttpPost("me/photo")]
    public async Task<ActionResult<UserProfileResponseDto>> UploadMyPhoto(
        IFormFile file,
        [FromServices] IWebHostEnvironment env,
        CancellationToken cancellationToken)
    {
        if (file is null)
        {
            return BadRequest("Photo file is required.");
        }

        var userId = GetCurrentUserId();
        await using var stream = file.OpenReadStream();
        var updated = await _userService.UpdateProfilePhotoAsync(
            userId,
            stream,
            file.FileName,
            file.ContentType,
            env.WebRootPath,
            cancellationToken);

        return Ok(updated);
    }

    [Authorize(Roles = "Admin,Dispatcher")]
    [HttpGet("drivers")]
    public async Task<ActionResult<IReadOnlyList<UserResponseDto>>> GetDrivers(
    [FromQuery] string? search,
    [FromQuery] bool? isActive,
    CancellationToken cancellationToken)
    {
        var drivers = await _userService.GetUsersAsync(search, "Driver", isActive ?? true, cancellationToken);
        return Ok(drivers);
    }

    private int GetCurrentUserId()
    {
        var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!int.TryParse(idValue, out var userId))
        {
            throw new UnauthorizedException("Invalid user token.");
        }

        return userId;
    }
}