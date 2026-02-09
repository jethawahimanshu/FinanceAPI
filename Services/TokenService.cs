using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FinanceAPI.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace FinanceAPI.Services;

public class TokenService : ITokenService
{
    private readonly IConfiguration _config; // access app settings

    public TokenService(IConfiguration config) => _config = config; // DI for configuration

    public string GenerateToken(User user)
    {
        var secret = _config["JwtSettings:SecretKey"]; // signing secret from config
        if (string.IsNullOrWhiteSpace(secret))
            throw new InvalidOperationException("JWT SecretKey is missing."); // fail fast if missing

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)); // build signing key
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256); // set signing algorithm

        var claims = new List<Claim> // user identity data in token
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()), // user id
            new(ClaimTypes.Name, user.UserName ?? string.Empty), // username
            new(ClaimTypes.Email, user.Email ?? string.Empty) // email
        };

        var token = new JwtSecurityToken(
            issuer: _config["JwtSettings:Issuer"], // token issuer
            audience: _config["JwtSettings:Audience"], // intended audience
            claims: claims, // payload claims
            expires: DateTime.UtcNow.AddHours(1), // expiry time
            signingCredentials: creds // signature
        );

        return new JwtSecurityTokenHandler().WriteToken(token); // serialize JWT
    }
}