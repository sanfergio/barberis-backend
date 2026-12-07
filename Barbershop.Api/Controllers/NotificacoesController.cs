using Barbershop.Api.Dtos;
using Barbershop.Api.Extensions;
using Barbershop.Api.Models;
using Barbershop.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http.Features;

namespace Barbershop.Api.Controllers;

[ApiController]
[Authorize(Roles = Papeis.Barbeiro + "," + Papeis.Cliente)]
public class NotificacoesController(INotificacoesService notificacoes, NotificacoesEventos eventos) : ControllerBase
{
    [HttpGet("api/notificacoes")]
    [ProducesResponseType(typeof(List<NotificacaoParceiroResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken) =>
        Ok(User.IsInRole(Papeis.Barbeiro)
            ? await notificacoes.ListarAsync(User.UsuarioId(), cancellationToken)
            : await notificacoes.ListarDoClienteAsync(User.UsuarioId(), cancellationToken));

    [HttpPost("api/notificacoes/{id:int}/lida")]
    public async Task<IActionResult> MarcarLida(int id, CancellationToken cancellationToken)
    {
        var usuarioId = User.UsuarioId();
        var papel = User.IsInRole(Papeis.Barbeiro) ? Papeis.Barbeiro : Papeis.Cliente;
        var lida = papel == Papeis.Barbeiro
            ? await notificacoes.MarcarLidaAsync(id, usuarioId, cancellationToken)
            : await notificacoes.MarcarLidaDoClienteAsync(id, usuarioId, cancellationToken);
        if (!lida)
            return NotFound();
        eventos.Publicar(papel, usuarioId);
        return NoContent();
    }

    [HttpGet("api/notificacoes/fluxo")]
    public async Task Fluxo(CancellationToken cancellationToken)
    {
        var papel = User.IsInRole(Papeis.Barbeiro) ? Papeis.Barbeiro : Papeis.Cliente;
        var (id, leitor) = eventos.Inscrever(papel, User.UsuarioId());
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
    [Authorize(Roles = Papeis.Barbeiro)]
    [ProducesResponseType(typeof(List<LembreteParceiroResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarLembretes(CancellationToken cancellationToken) =>
        Ok(await notificacoes.ListarLembretesAsync(User.UsuarioId(), cancellationToken));
}
