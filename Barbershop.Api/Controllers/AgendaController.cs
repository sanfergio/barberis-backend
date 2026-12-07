using Barbershop.Api.Dtos;
using Barbershop.Api.Extensions;
using Barbershop.Api.Models;
using Barbershop.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Barbershop.Api.Controllers;

[ApiController]
[Authorize(Roles = Papeis.Barbeiro)]
[Route("api/agenda")]
public class AgendaController(AgendaBarbeiroService agenda) : ControllerBase
{
    [HttpGet("lembretes")]
    [ProducesResponseType(typeof(List<LembreteParceiroResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarLembretes(CancellationToken cancellationToken) =>
        Ok(await agenda.ListarLembretesAsync(User.UsuarioId(), cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] int profissionalId, [FromQuery] DateOnly data) =>
        Ok(await agenda.ListarDoDiaAsync(profissionalId, data, User.UsuarioId()));

    [HttpGet("semana")]
    public async Task<IActionResult> ListarSemana([FromQuery] int profissionalId, [FromQuery] DateOnly data) =>
        Ok(await agenda.ListarDaSemanaAsync(profissionalId, data, User.UsuarioId()));

    [HttpGet("bloqueios")]
    public async Task<IActionResult> ListarBloqueios([FromQuery] int profissionalId, [FromQuery] DateOnly data) =>
        Ok(await agenda.ListarBloqueiosAsync(profissionalId, data, User.UsuarioId()));

    [HttpGet("bloqueios/semana")]
    public async Task<IActionResult> ListarBloqueiosSemana([FromQuery] int profissionalId, [FromQuery] DateOnly data) =>
        Ok(await agenda.ListarBloqueiosDaSemanaAsync(profissionalId, data, User.UsuarioId()));

    [HttpPost("bloqueios")]
    public async Task<IActionResult> CriarBloqueio(BloqueioRequest request)
    {
        var resposta = await agenda.CriarBloqueioAsync(request, User.UsuarioId());
        return Created($"/api/agenda/bloqueios/{resposta.Id}", resposta);
    }

    [HttpDelete("bloqueios/{id:int}")]
    public async Task<IActionResult> RemoverBloqueio(int id)
    {
        await agenda.RemoverBloqueioAsync(id, User.UsuarioId());
        return NoContent();
    }
}
