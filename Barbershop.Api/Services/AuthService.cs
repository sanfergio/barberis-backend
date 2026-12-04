using Barbershop.Api.Dtos;
using Barbershop.Api.Exceptions;
using Barbershop.Api.Models;
using Barbershop.Api.Repositories;
using Microsoft.AspNetCore.Identity;

namespace Barbershop.Api.Services;

public class AuthService(IUsuarioRepository usuarios, TokenService tokens, IPasswordHasher<Usuario> hasher)
{
    public async Task<SessaoResponse> CadastrarAsync(CadastroRequest request, string papel)
    {
        var email = request.Email.Trim().ToLowerInvariant();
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
        usuario.SenhaHash = hasher.HashPassword(usuario, request.Senha);
        await usuarios.AdicionarAsync(usuario);

        return SessaoResponse.De(usuario, tokens.Gerar(usuario));
    }

    public async Task<SessaoResponse> EntrarAsync(LoginRequest request, string papel)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var usuario = await usuarios.BuscarPorEmailAsync(email);
        if (usuario is null || usuario.Papel != papel || hasher.VerifyHashedPassword(usuario, usuario.SenhaHash, request.Senha) == PasswordVerificationResult.Failed)
        {
            throw new NaoAutorizadoException("E-mail ou senha inválidos.");
        }

        return SessaoResponse.De(usuario, tokens.Gerar(usuario));
    }
}
