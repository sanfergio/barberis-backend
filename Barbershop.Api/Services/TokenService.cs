using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Barbershop.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace Barbershop.Api.Services;

public class TokenService(IConfiguration configuracao)
{
    public string Gerar(Usuario usuario)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(JwtRegisteredClaimNames.Name, usuario.Nome),
            new("role", usuario.Papel)
        };
        if (usuario.Telefone is not null)
        {
            claims.Add(new Claim("telefone", usuario.Telefone));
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
