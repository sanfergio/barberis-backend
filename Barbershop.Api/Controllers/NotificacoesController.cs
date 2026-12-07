using Barbershop.Api.Dtos;
using Barbershop.Api.Extensions;
using Barbershop.Api.Models;
using Barbershop.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http.Features;

namespace Barbershop.Api.Controllers;

[ApiController]
[Authorize(Roles = Papeis.Barbeiro)]
public class NotificacoesController(INotificacoesService notificacoes, NotificacoesEventos eventos) : ControllerBase
{
    [HttpGet("api/notificacoes")]
    [ProducesResponseType(typeof(List<NotificacaoParceiroResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken) =>
        Ok(await notificacoes.ListarAsync(User.UsuarioId(), cancellationToken));

    [HttpPost("api/notificacoes/{id:int}/lida")]
    public async Task<IActionResult> MarcarLida(int id, CancellationToken cancellationToken)
    {
        var donoId = User.UsuarioId();
        if (!await notificacoes.MarcarLidaAsync(id, donoId, cancellationToken))
            return NotFound();
        eventos.Publicar(donoId);
        return NoContent();
    }

    [HttpGet("api/notificacoes/fluxo")]
    public async Task Fluxo(CancellationToken cancellationToken)
    {
        var (id, leitor) = eventos.Inscrever(User.UsuarioId());
        try
        {
            HttpContext.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
            Response.ContentType = "text/event-stream";
            Response.Headers.CacheControl = "no-cache, no-store";
            Response.Headers["X-Accel-Buffering"] = "no";
            while (!cancellationToken.IsCancellationRequested)
            {
                await Response.WriteAsync("data: atualizar\n\n", cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);
                using var espera = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                espera.CancelAfter(TimeSpan.FromSeconds(15));
                try
                {
                    await leitor.ReadAsync(espera.Token);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                }
            }
        }
        finally
        {
            eventos.Remover(id);
        }
    }

    [HttpGet("api/notificacoes/lembretes")]
    [HttpGet("api/agenda/lembretes")]
    [ProducesResponseType(typeof(List<LembreteParceiroResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarLembretes(CancellationToken cancellationToken) =>
        Ok(await notificacoes.ListarLembretesAsync(User.UsuarioId(), cancellationToken));
}
