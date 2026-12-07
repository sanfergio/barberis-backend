using Barbershop.Api.Dtos;
using Barbershop.Api.Extensions;
using Barbershop.Api.Models;
using Barbershop.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Barbershop.Api.Controllers;

[ApiController]
[Authorize(Roles = Papeis.Cliente)]
[Route("api/agendamentos")]
public class AgendamentosController(AgendamentoService agendamentos) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar() =>
        Ok(await agendamentos.ListarDoClienteAsync(User.UsuarioId(), User.TelefoneDoCliente()));

    [HttpPost]
    public async Task<IActionResult> Criar(AgendamentoRequest request)
    {
        var resposta = await agendamentos.CriarAsync(request, User.TelefoneDoCliente(), User.UsuarioId());
        return Created($"/api/agendamentos/{resposta.Id}", resposta);
    }

    [HttpPost("{id:int}/cancelar")]
    public async Task<IActionResult> Cancelar(int id, CancelarAgendamentoRequest request) =>
        Ok(await agendamentos.CancelarAsync(id, request, User.TelefoneDoCliente(), User.UsuarioId()));

    [HttpPost("{id:int}/remarcar")]
    public async Task<IActionResult> Remarcar(int id, RemarcarAgendamentoRequest request) =>
        Ok(await agendamentos.RemarcarAsync(id, request, User.TelefoneDoCliente(), User.UsuarioId()));
}
