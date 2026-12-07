using Barbershop.Api.Dtos;
using Barbershop.Api.Exceptions;
using Barbershop.Api.Models;
using Barbershop.Api.Repositories;

namespace Barbershop.Api.Services;

public class AuthService(
    IUsuarioRepository usuarios,
    ICodigoAutenticacaoRepository codigos,
    IEmailService correio,
    TokenService tokens)
{
    public async Task SolicitarCodigoAsync(string email)
    {
        var normalizado = email.Trim().ToLowerInvariant();
        var codigo = Random.Shared.Next(0, 10000).ToString("D4");

        await codigos.RemoverDoEmailAsync(normalizado);
        await codigos.AdicionarAsync(new CodigoAutenticacao
        {
            Email = normalizado,
            Codigo = codigo,
            ExpiraEmUtc = DateTime.UtcNow.AddMinutes(10)
        });
        await correio.EnviarCodigoAsync(normalizado, codigo);
    }

    public async Task<SessaoResponse> CadastrarAsync(CadastroRequest request, string papel)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        await ValidarCodigoAsync(email, request.Codigo);
        if (await usuarios.BuscarPorEmailAsync(email) is not null)
        {
            throw new ConflitoException("E-mail já cadastrado.");
        }

        var usuario = new Usuario
        {
            Nome = request.Nome,
            Email = email,
            Telefone = request.Telefone,
            Papel = papel
        };
        await usuarios.AdicionarAsync(usuario);

        return SessaoResponse.De(usuario, tokens.Gerar(usuario));
    }

    public async Task<SessaoResponse> EntrarAsync(LoginRequest request, string papel)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var usuario = await usuarios.BuscarPorEmailAsync(email);
        if (usuario is null || usuario.Papel != papel)
        {
            throw new NaoAutorizadoException("E-mail ou código inválidos.");
        }

        await ValidarCodigoAsync(email, request.Codigo);

        return SessaoResponse.De(usuario, tokens.Gerar(usuario));
    }

    private async Task ValidarCodigoAsync(string email, string codigo)
    {
        if (!await codigos.ExisteValidoAsync(email, codigo, DateTime.UtcNow))
        {
            throw new NaoAutorizadoException("E-mail ou código inválidos.");
        }

        await codigos.RemoverDoEmailAsync(email);
    }
}
