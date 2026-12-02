using GeorgiaTechLibrary.Services;
using GeorgiaTechLibrary.Models;
using GeorgiaTechLibrary.Workers;
using Microsoft.AspNetCore.Mvc;

namespace GeorgiaTechLibrary.Controllers;

[ApiController]
[Route("[controller]")]
public class AuthController(TokenService tokenService,IConfiguration configuration) : ControllerBase
{
    [HttpPost("Login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest loginRequest)
    {
        var foundUser = new Customer();
        var worker = new CustomerWorker(configuration);
        foundUser = await worker.CustomerLogin(loginRequest);
        
        if(!string.IsNullOrEmpty(foundUser.Email) && foundUser.Email != loginRequest.Email)
            return Unauthorized("Invalid credentials");
        
        var token = tokenService.GenerateToken(foundUser);
        return Ok(new { token });
    }

}