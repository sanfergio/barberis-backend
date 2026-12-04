using Barbershop.Api.Dtos;
using Barbershop.Api.Extensions;
using Barbershop.Api.Models;
using Barbershop.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Barbershop.Api.Controllers;

[ApiController]
[Route("api/barbearias")]
public class BarbeariasController(BarbeariaService barbearias) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Buscar([FromQuery] double? latitude, [FromQuery] double? longitude, [FromQuery] double raioKm = 10) =>
        Ok(await barbearias.BuscarAsync(latitude, longitude, raioKm));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detalhar(int id) =>
        Ok(await barbearias.DetalharAsync(id));

    [HttpGet("apelido/{nickname}")]
    public async Task<IActionResult> DetalharPorNickname(string nickname) =>
        Ok(await barbearias.DetalharPorNicknameAsync(nickname));

    [Authorize(Roles = Papeis.Barbeiro)]
    [HttpGet("minhas")]
    public async Task<IActionResult> Minhas() =>
        Ok(await barbearias.MinhasAsync(User.UsuarioId()));

    [Authorize(Roles = Papeis.Barbeiro)]
    [HttpPost]
    public async Task<IActionResult> Criar(BarbeariaRequest request)
    {
        var resposta = await barbearias.CriarAsync(request, User.UsuarioId());
        return Created($"/api/barbearias/{resposta.Id}", resposta);
    }

    [Authorize(Roles = Papeis.Barbeiro)]
    [HttpPost("{id:int}/profissionais")]
    public async Task<IActionResult> AdicionarProfissional(int id, ProfissionalRequest request)
    {
        var resposta = await barbearias.AdicionarProfissionalAsync(id, request, User.UsuarioId());
        return Created($"/api/barbearias/{id}", resposta);
    }

    [Authorize(Roles = Papeis.Barbeiro)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> AtualizarPerfil(int id, BarbeariaPerfilRequest request)
    {
        await barbearias.AtualizarPerfilAsync(id, request, User.UsuarioId());
        return NoContent();
    }

    [Authorize(Roles = Papeis.Barbeiro)]
    [HttpPost("{id:int}/imagens")]
    public async Task<IActionResult> AdicionarImagem(int id, ImagemRequest request)
    {
        await barbearias.AdicionarImagemAsync(id, request, User.UsuarioId());
        return NoContent();
    }
}
