using System.Collections.Concurrent;
using System.Threading.Channels;

namespace Barbershop.Api.Services;

public sealed class NotificacoesEventos
{
    private readonly ConcurrentDictionary<Guid, (string Papel, int UsuarioId, Channel<bool> Canal)> conexoes = new();
    private readonly Channel<bool> pendentes = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    public (Guid Id, ChannelReader<bool> Leitor) Inscrever(string papel, int usuarioId)
    {
        var id = Guid.NewGuid();
        var canal = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });
        conexoes[id] = (papel, usuarioId, canal);
        return (id, canal.Reader);
    }

    public void Remover(Guid id) => conexoes.TryRemove(id, out _);

    public void Publicar(string papel, int usuarioId)
    {
        pendentes.Writer.TryWrite(true);
        foreach (var conexao in conexoes.Values)
            if (conexao.Papel == papel && conexao.UsuarioId == usuarioId)
                conexao.Canal.Writer.TryWrite(true);
    }

    public async Task AguardarPendentesAsync(CancellationToken cancellationToken)
    {
        using var espera = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        espera.CancelAfter(TimeSpan.FromMinutes(5));
        try
        {
            await pendentes.Reader.ReadAsync(espera.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
        }
    }
}
