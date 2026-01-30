using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace RealTimeChat.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public abstract class BaseApiController : ControllerBase
{
    protected Guid CurrentUserId
    {
        get
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
        }
    }

    protected string CurrentUsername => User.FindFirst(ClaimTypes.Name)?.Value ?? string.Empty;
}
