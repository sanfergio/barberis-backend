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
    [HttpGet("minhas/{id:int}")]
    public async Task<IActionResult> Minha(int id) =>
        Ok(await barbearias.DetalharDoDonoAsync(id, User.UsuarioId()));

    [Authorize(Roles = Papeis.Barbeiro)]
    [HttpPost]
    public async Task<IActionResult> Criar(BarbeariaRequest request)
    {
        var resposta = await barbearias.CriarAsync(request, User.UsuarioId());
        return Created($"/api/barbearias/minhas/{resposta.Id}", resposta);
    }

    [Authorize(Roles = Papeis.Barbeiro)]
    [HttpPost("{id:int}/profissionais")]
    public async Task<IActionResult> AdicionarProfissional(int id, ProfissionalRequest request)
    {
        var resposta = await barbearias.AdicionarProfissionalAsync(id, request, User.UsuarioId());
        return Created($"/api/barbearias/{id}", resposta);
    }

    [Authorize(Roles = Papeis.Barbeiro)]
    [HttpPut("{id:int}/profissionais/{profissionalId:int}")]
    [ProducesResponseType(typeof(ProfissionalResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AtualizarProfissional(int id, int profissionalId, ProfissionalRequest request) =>
        Ok(await barbearias.AtualizarProfissionalAsync(id, profissionalId, request, User.UsuarioId()));

    [Authorize(Roles = Papeis.Barbeiro)]
    [HttpDelete("{id:int}/profissionais/{profissionalId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemoverProfissional(int id, int profissionalId)
    {
        await barbearias.RemoverProfissionalAsync(id, profissionalId, User.UsuarioId());
        return NoContent();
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

    [Authorize(Roles = Papeis.Barbeiro)]
    [HttpPost("{id:int}/imagens/upload")]
    [RequestSizeLimit(5 * 1024 * 1024 + 65536)]
    public async Task<IActionResult> EnviarImagem(int id, IFormFile arquivo)
    {
        await barbearias.EnviarImagemAsync(id, arquivo, User.UsuarioId());
        return NoContent();
    }

    [Authorize(Roles = Papeis.Barbeiro)]
    [HttpPut("{id:int}/imagens/{imagemId:int}/principal")]
    public async Task<IActionResult> DefinirImagemPrincipal(int id, int imagemId)
    {
        await barbearias.DefinirImagemPrincipalAsync(id, imagemId, User.UsuarioId());
        return NoContent();
    }

    [Authorize(Roles = Papeis.Barbeiro)]
    [HttpDelete("{id:int}/imagens/{imagemId:int}")]
    public async Task<IActionResult> RemoverImagem(int id, int imagemId)
    {
        await barbearias.RemoverImagemAsync(id, imagemId, User.UsuarioId());
        return NoContent();
    }
}
