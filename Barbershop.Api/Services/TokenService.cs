using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Barbershop.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace Barbershop.Api.Services;

public class TokenService(IConfiguration configuracao)
{
    public string Gerar(IConta conta, string papel)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, conta.Id.ToString()),
            new(JwtRegisteredClaimNames.Name, conta.Nome),
            new("role", papel)
        };
        if (conta.Telefone is not null)
        {
            claims.Add(new Claim("telefone", conta.Telefone));
        }

        var chave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuracao["Jwt:Chave"]!));
        var token = new JwtSecurityToken(
            issuer: configuracao["Jwt:Emissor"],
            audience: configuracao["Jwt:Audiencia"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: new SigningCredentials(chave, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
