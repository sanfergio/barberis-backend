using Barbershop.Api.Dtos;
using Barbershop.Api.Exceptions;
using Barbershop.Api.Models;
using Barbershop.Api.Repositories;

namespace Barbershop.Api.Services;

public class AuthService(
    IBarbeiroRepository barbeiros,
    IClienteRepository clientes,
    ICodigoAutenticacaoRepository codigos,
    IEmailService correio,
    TokenService tokens)
{
    private const int MaxTentativasCodigo = 5;
    private const string VersaoTermosAtual = "1.0";

    public async Task SolicitarCodigoCadastroAsync(string email, string papel)
    {
        var normalizado = Normalizar(email);
        if (await BuscarContaAsync(normalizado, papel) is not null)
        {
            throw new ConflitoException("E-mail já cadastrado.");
        }

        await EnviarCodigoAsync(normalizado, papel);
    }

    public async Task SolicitarCodigoLoginAsync(string email, string papel)
    {
        var normalizado = Normalizar(email);
        if (await BuscarContaAsync(normalizado, papel) is null)
        {
            throw new NaoEncontradoException("Conta não encontrada.");
        }

        await EnviarCodigoAsync(normalizado, papel);
    }

    public async Task<SessaoResponse> CadastrarAsync(CadastroRequest request, string papel)
    {
        var email = Normalizar(request.Email);
        await ValidarCodigoAsync(email, request.Codigo, papel);
        if (papel == Papeis.Cliente && request.VersaoTermos != VersaoTermosAtual)
        {
            throw new ValidacaoException("Aceite os termos de uso vigentes para criar a conta.");
        }
        if (await BuscarContaAsync(email, papel) is not null)
        {
            throw new ConflitoException("E-mail já cadastrado.");
        }

        var conta = await CriarContaAsync(request, email, papel);

        return SessaoResponse.De(conta, papel, tokens.Gerar(conta, papel));
    }

    public async Task<SessaoResponse> EntrarAsync(LoginRequest request, string papel)
    {
        var email = Normalizar(request.Email);
        var conta = await BuscarContaAsync(email, papel)
            ?? throw new NaoEncontradoException("Conta não encontrada.");
        await ValidarCodigoAsync(email, request.Codigo, papel);

        return SessaoResponse.De(conta, papel, tokens.Gerar(conta, papel));
    }

    private static string Normalizar(string email) => email.Trim().ToLowerInvariant();

    private async Task<IConta?> BuscarContaAsync(string email, string papel)
    {
        if (papel == Papeis.Barbeiro)
        {
            return await barbeiros.BuscarPorEmailAsync(email);
        }

        return await clientes.BuscarPorEmailAsync(email);
    }

    private async Task<IConta> CriarContaAsync(CadastroRequest request, string email, string papel)
    {
        if (papel == Papeis.Barbeiro)
        {
            var barbeiro = new Barbeiro { Nome = request.Nome, Email = email, Telefone = request.Telefone };
            await barbeiros.AdicionarAsync(barbeiro);
            return barbeiro;
        }

        var cliente = new Cliente
        {
            Nome = request.Nome,
            Email = email,
            Telefone = request.Telefone,
            TermosAceitosEmUtc = DateTimeOffset.UtcNow,
            VersaoTermosAceitos = request.VersaoTermos
        };
        await clientes.AdicionarAsync(cliente);
        return cliente;
    }

    private async Task EnviarCodigoAsync(string email, string papel)
    {
        var codigo = Random.Shared.Next(0, 10000).ToString("D4");

        await codigos.SubstituirAsync(new CodigoAutenticacao
        {
            Papel = papel,
            Email = email,
            Codigo = codigo,
            ExpiraEmUtc = DateTime.UtcNow.AddMinutes(10)
        });
        await correio.EnviarCodigoAsync(email, codigo);
    }

    private async Task ValidarCodigoAsync(string email, string codigo, string papel)
    {
        var agoraUtc = DateTime.UtcNow;
        if (!await codigos.ConsumirValidoAsync(papel, email, codigo, agoraUtc, MaxTentativasCodigo))
        {
            await codigos.RegistrarTentativaFalhaAsync(papel, email, agoraUtc, MaxTentativasCodigo);
            throw new NaoAutorizadoException("Código inválido ou expirado.");
        }
    }
}
