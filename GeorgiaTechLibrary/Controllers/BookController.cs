using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GeorgiaTechLibrary.Controllers;


[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BookController : ControllerBase
{
    [HttpGet]
    public IActionResult GetProfile()
    {
        var foo = User.Identity?.Name;
        return Ok(new
            {
                Message = $"Hello {foo}!",
                IsLoggedIn = true,
            }
            );
    }
    
}