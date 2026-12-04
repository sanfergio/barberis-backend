using Barbershop.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Barbershop.Api.Controllers;

[ApiController]
[Route("api/horarios-disponiveis")]
public class HorariosController(AgendamentoService agendamentos) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] int profissionalId, [FromQuery] DateOnly data, [FromQuery] List<int> servicoIds) =>
        Ok(await agendamentos.HorariosDisponiveisAsync(profissionalId, data, servicoIds));
}
