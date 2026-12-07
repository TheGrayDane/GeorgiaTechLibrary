using GeorgiaTechLibrary.Models;
using GeorgiaTechLibrary.Workers;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace GeorgiaTechLibrary.Controllers;

[ApiController, Route("api/[controller]")]
public class AuthController(IConfiguration configuration, JwtSettings settings) : ControllerBase
{
    [HttpPost("Login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest loginRequest)
    {
        var foundUser = new Customer();
        var worker = new CustomerWorker(configuration);
        foundUser = await worker.CustomerLogin(loginRequest);
        
        var expires = DateTime.UtcNow.AddMinutes(settings.ExpiresMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, foundUser.CustomerId.ToString()),
                new Claim("id", foundUser.CustomerId.ToString()),
                new Claim("name", foundUser.Email)
            ]),
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            Expires = expires,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key)),
                SecurityAlgorithms.HmacSha256)
        };
        var token = new JsonWebTokenHandler().CreateToken(descriptor);

        return Ok(new { accessToken = token, tokenType = "Bearer", expiresAtUtc = expires });
    }

}