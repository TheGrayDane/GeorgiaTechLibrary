using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GeorgiaTechLibrary.Controllers;

[ApiController, Route("api/[controller]"), Authorize]
public class ProfileController : ControllerBase
{
    [HttpGet("GetProfile")]
    public IActionResult GetProfile()
    {
        
        var userId = User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        return Ok(
        );
    }

    public IActionResult UpdateProfile(string token)
    {
        return Ok(token);
    }
}