using Barbershop.Api.Dtos;
using Barbershop.Api.Extensions;
using Barbershop.Api.Models;
using Barbershop.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Barbershop.Api.Controllers;

[ApiController]
[Route("api/barbearias/{barbeariaId:int}/servicos")]
public class ServicosController(ServicoService servicos) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(int barbeariaId) =>
        Ok(await servicos.ListarAsync(barbeariaId));

    [Authorize(Roles = Papeis.Barbeiro)]
    [HttpPost]
    public async Task<IActionResult> Criar(int barbeariaId, ServicoRequest request)
    {
        var resposta = await servicos.CriarAsync(barbeariaId, request, User.UsuarioId());
        return Created($"/api/barbearias/{barbeariaId}/servicos/{resposta.Id}", resposta);
    }

    [Authorize(Roles = Papeis.Barbeiro)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Atualizar(int barbeariaId, int id, ServicoRequest request) =>
        Ok(await servicos.AtualizarAsync(barbeariaId, id, request, User.UsuarioId()));

    [Authorize(Roles = Papeis.Barbeiro)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Remover(int barbeariaId, int id)
    {
        await servicos.RemoverAsync(barbeariaId, id, User.UsuarioId());
        return NoContent();
    }
}
