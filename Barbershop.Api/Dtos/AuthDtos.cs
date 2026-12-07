using System.ComponentModel.DataAnnotations;
using Barbershop.Api.Models;

namespace Barbershop.Api.Dtos;

public record CadastroRequest(
    [Required, StringLength(80)] string Nome,
    [Required, EmailAddress, StringLength(120)] string Email,
    [Required, Phone] string Telefone,
    [Required, RegularExpression(@"^\d{4}$")] string Codigo,
    string? VersaoTermos = null);

public record SolicitarCodigoRequest([Required, EmailAddress, StringLength(120)] string Email);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required, RegularExpression(@"^\d{4}$")] string Codigo);

public record SessaoResponse(string Token, string Nome, string Papel, string? Telefone)
{
    public static SessaoResponse De(IConta conta, string papel, string token) =>
        new(token, conta.Nome, papel, conta.Telefone);
}
