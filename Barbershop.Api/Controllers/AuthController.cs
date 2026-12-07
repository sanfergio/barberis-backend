using Barbershop.Api.Dtos;
using Barbershop.Api.Models;
using Barbershop.Api.Services;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;

namespace Barbershop.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AuthService auth) : ControllerBase
{
    [HttpPost("barbeiro/cadastro/codigo")]
    public async Task<IActionResult> SolicitarCodigoCadastroBarbeiro(SolicitarCodigoRequest request)
    {
        await auth.SolicitarCodigoCadastroAsync(request.Email, Papeis.Barbeiro);
        return Accepted();
    }

    [HttpPost("barbeiro/login/codigo")]
    public async Task<IActionResult> SolicitarCodigoLoginBarbeiro(SolicitarCodigoRequest request)
    {
        await auth.SolicitarCodigoLoginAsync(request.Email, Papeis.Barbeiro);
        return Accepted();
    }

    [HttpPost("cliente/cadastro/codigo")]
    public async Task<IActionResult> SolicitarCodigoCadastroCliente(SolicitarCodigoRequest request)
    {
        await auth.SolicitarCodigoCadastroAsync(request.Email, Papeis.Cliente);
        return Accepted();
    }

    [HttpPost("cliente/login/codigo")]
    public async Task<IActionResult> SolicitarCodigoLoginCliente(SolicitarCodigoRequest request)
    {
        await auth.SolicitarCodigoLoginAsync(request.Email, Papeis.Cliente);
        return Accepted();
    }

    [HttpPost("barbeiro/cadastro")]
    [EnableRateLimiting("AuthCodeValidation")]
    public Task<IActionResult> CadastrarBarbeiro(CadastroRequest request) => Cadastrar(request, Papeis.Barbeiro);

    [HttpPost("barbeiro/login")]
    [EnableRateLimiting("AuthCodeValidation")]
    public Task<IActionResult> EntrarBarbeiro(LoginRequest request) => Entrar(request, Papeis.Barbeiro);

    [HttpPost("cliente/cadastro")]
    [EnableRateLimiting("AuthCodeValidation")]
    public Task<IActionResult> CadastrarCliente(CadastroRequest request) => Cadastrar(request, Papeis.Cliente);

    [HttpPost("cliente/login")]
    [EnableRateLimiting("AuthCodeValidation")]
    public Task<IActionResult> EntrarCliente(LoginRequest request) => Entrar(request, Papeis.Cliente);

    private async Task<IActionResult> Cadastrar(CadastroRequest request, string papel)
    {
        var sessao = await auth.CadastrarAsync(request, papel);
        return Created($"/api/auth/{papel.ToLowerInvariant()}/cadastro", sessao);
    }

    private async Task<IActionResult> Entrar(LoginRequest request, string papel) =>
        Ok(await auth.EntrarAsync(request, papel));
}
