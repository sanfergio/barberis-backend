using Barbershop.Api.Dtos;
using Barbershop.Api.Exceptions;
using Barbershop.Api.Models;
using Barbershop.Api.Repositories;

namespace Barbershop.Api.Services;

public interface IAvaliacaoService
{
    Task<List<AvaliacaoResponse>> ListarAsync(int barbeariaId, CancellationToken cancellationToken);
    Task<AvaliacaoResponse> BuscarAsync(int barbeariaId, int id, CancellationToken cancellationToken);
    Task<AvaliacaoResponse> CriarAsync(int barbeariaId, int clienteId, AvaliacaoRequest request, CancellationToken cancellationToken);
}

public sealed class AvaliacaoService(IAvaliacaoRepository avaliacoes, IBarbeariaRepository barbearias) : IAvaliacaoService
{
    public async Task<List<AvaliacaoResponse>> ListarAsync(int barbeariaId, CancellationToken cancellationToken)
    {
        await VerificarBarbeariaAsync(barbeariaId);
        return await avaliacoes.ListarAsync(barbeariaId, cancellationToken);
    }

    public async Task<AvaliacaoResponse> BuscarAsync(int barbeariaId, int id, CancellationToken cancellationToken) =>
        await avaliacoes.BuscarAsync(barbeariaId, id, cancellationToken)
        ?? throw new NaoEncontradoException("Avaliação não encontrada.");

    public async Task<AvaliacaoResponse> CriarAsync(int barbeariaId, int clienteId, AvaliacaoRequest request, CancellationToken cancellationToken)
    {
        await VerificarBarbeariaAsync(barbeariaId);
        var autor = await avaliacoes.NomeClienteAsync(clienteId, cancellationToken)
            ?? throw new NaoEncontradoException("Conta não encontrada.");
        var profissional = await avaliacoes.NomeProfissionalAsync(request.ProfissionalId, barbeariaId, cancellationToken)
            ?? throw new ValidacaoException("Selecione um barbeiro ativo desta barbearia.");
        var comentario = request.Comentario.Trim();
        if (comentario.Length == 0)
            throw new ValidacaoException("Escreva um comentário.");
        var avaliacao = new Avaliacao
        {
            BarbeariaId = barbeariaId,
            ClienteId = clienteId,
            ProfissionalId = request.ProfissionalId,
            Nota = request.Nota,
            Comentario = comentario,
            CriadaEm = DateTimeOffset.UtcNow
        };
        await avaliacoes.AdicionarAsync(avaliacao, cancellationToken);
        return new AvaliacaoResponse(avaliacao.Id, autor, avaliacao.ProfissionalId, profissional, avaliacao.Nota, avaliacao.Comentario, avaliacao.CriadaEm);
    }

    private async Task VerificarBarbeariaAsync(int id)
    {
        if (await barbearias.BuscarPublicadaAsync(id) is null)
            throw new NaoEncontradoException("Barbearia não encontrada.");
    }
}
