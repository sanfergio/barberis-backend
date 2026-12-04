using System.Security.Claims;

namespace Barbershop.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int UsuarioId(this ClaimsPrincipal usuario) =>
        int.Parse(usuario.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    public static string TelefoneDoCliente(this ClaimsPrincipal usuario) =>
        usuario.FindFirst("telefone")?.Value ?? string.Empty;
}
