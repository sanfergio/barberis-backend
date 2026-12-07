using Barbershop.Api.Dtos;
using Barbershop.Api.Models;
using Barbershop.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Barbershop.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AuthService auth) : ControllerBase
{
    [HttpPost("codigo")]
    public async Task<IActionResult> SolicitarCodigo(SolicitarCodigoRequest request)
    {
        await auth.SolicitarCodigoAsync(request.Email);
        return Accepted();
    }

    [HttpPost("barbeiro/cadastro")]
    public Task<IActionResult> CadastrarBarbeiro(CadastroRequest request) => Cadastrar(request, Papeis.Barbeiro);

    [HttpPost("barbeiro/login")]
    public Task<IActionResult> EntrarBarbeiro(LoginRequest request) => Entrar(request, Papeis.Barbeiro);

    [HttpPost("cliente/cadastro")]
    public Task<IActionResult> CadastrarCliente(CadastroRequest request) => Cadastrar(request, Papeis.Cliente);

    [HttpPost("cliente/login")]
    public Task<IActionResult> EntrarCliente(LoginRequest request) => Entrar(request, Papeis.Cliente);

    private async Task<IActionResult> Cadastrar(CadastroRequest request, string papel)
    {
        var sessao = await auth.CadastrarAsync(request, papel);
        return Created($"/api/auth/{papel.ToLowerInvariant()}/cadastro", sessao);
    }

    private async Task<IActionResult> Entrar(LoginRequest request, string papel) =>
        Ok(await auth.EntrarAsync(request, papel));
}
