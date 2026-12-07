using Barbershop.Api.Dtos;
using Barbershop.Api.Extensions;
using Barbershop.Api.Models;
using Barbershop.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Barbershop.Api.Controllers;

[ApiController]
[Route("api/barbearias/{barbeariaId:int}/avaliacoes")]
public class AvaliacoesController(IAvaliacaoService avaliacoes) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<AvaliacaoResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(int barbeariaId, CancellationToken cancellationToken) =>
        Ok(await avaliacoes.ListarAsync(barbeariaId, cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AvaliacaoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Buscar(int barbeariaId, int id, CancellationToken cancellationToken) =>
        Ok(await avaliacoes.BuscarAsync(barbeariaId, id, cancellationToken));

    [Authorize(Roles = Papeis.Cliente)]
    [HttpPost]
    [ProducesResponseType(typeof(AvaliacaoResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Criar(int barbeariaId, AvaliacaoRequest request, CancellationToken cancellationToken)
    {
        var resposta = await avaliacoes.CriarAsync(barbeariaId, User.UsuarioId(), request, cancellationToken);
        return CreatedAtAction(nameof(Buscar), new { barbeariaId, id = resposta.Id }, resposta);
    }
}
