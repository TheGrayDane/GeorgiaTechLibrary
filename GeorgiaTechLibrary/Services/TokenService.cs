using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using GeorgiaTechLibrary.Models;
using Microsoft.IdentityModel.Tokens;

namespace GeorgiaTechLibrary.Services;

public class TokenService
{
    private readonly IConfiguration _config;
    private readonly string _secretKey;
    private readonly int _accessTokenExpiryMinutes;

    public TokenService(IConfiguration config)
    {
        _config = config;
        _secretKey = config["JwtSettings:Secret"];
        _accessTokenExpiryMinutes = config.GetValue<int>("JwtSettings:ExpiresMinutes", 60);
    }

    public string GenerateToken(Customer user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.CustomerId.ToString()),
            new Claim(ClaimTypes.Email, user.Email)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _config["JwtSettings:Issuer"],
            audience: _config["JwtSettings:Audience"],
            claims: claims,
            expires: DateTime.Now.AddMinutes(_accessTokenExpiryMinutes),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}