using MediatR;
using Microsoft.AspNetCore.Mvc;
using TixHub.API.Common;
using TixHub.Application.Accounts.Commands.Login;
using TixHub.Application.Accounts.Commands.Register;

namespace TixHub.API.Controllers;

[Route("api/auth")]
public sealed class AuthController(ISender sender) : ApiController(sender)
{
    /// <summary>US-1.1: Register as a new customer.</summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(RegisterResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> Register([FromBody] RegisterCommand command, CancellationToken ct)
    {
        var result = await Sender.Send(command, ct);
        return result.IsFailure ? Problem(result.Error) : CreatedAtAction(nameof(Register), result.Value);
    }

    /// <summary>US-1.1: Sign in.</summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Login([FromBody] LoginCommand command, CancellationToken ct)
    {
        var result = await Sender.Send(command, ct);
        return result.IsFailure ? Problem(result.Error) : Ok(result.Value);
    }
}
