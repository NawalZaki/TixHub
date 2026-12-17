using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TixHub.API.Common;
using TixHub.Application.Accounts.Commands.GrantRole;

namespace TixHub.API.Controllers;

[Route("api/admin")]
[Authorize(Roles = "Administrator")]
public sealed class AdminController(ISender sender) : ApiController(sender)
{
    /// <summary>US-1.2: Administrator grants a role to a user.</summary>
    [HttpPost("users/{userId:guid}/roles")]
    public async Task<IActionResult> GrantRole(Guid userId, [FromBody] GrantRoleRequest request, CancellationToken ct)
    {
        var result = await Sender.Send(new GrantRoleCommand(userId, request.Role), ct);
        return result.IsFailure ? Problem(result.Error) : NoContent();
    }
}

public sealed record GrantRoleRequest(TixHub.Domain.Accounts.Enums.Role Role);
