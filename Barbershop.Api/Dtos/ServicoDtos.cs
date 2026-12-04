using System.ComponentModel.DataAnnotations;
using Barbershop.Api.Models;

namespace Barbershop.Api.Dtos;

public record ServicoRequest(
    [Required, StringLength(80)] string Nome,
    [Range(0.01, 9999)] decimal Preco,
    [Range(10, 480)] int DuracaoMinutos,
    bool Ativo = true,
    bool EhPacote = false,
    List<int>? ServicoIds = null);

public record ServicoResponse(int Id, int BarbeariaId, string Nome, decimal Preco, int DuracaoMinutos, bool Ativo, bool EhPacote, List<int> ServicoIds)
{
    public static ServicoResponse De(Servico servico) => new(
        servico.Id,
        servico.BarbeariaId,
        servico.Nome,
        servico.Preco,
        servico.DuracaoMinutos,
        servico.Ativo,
        servico.EhPacote,
        servico.ItensDoPacote.Select(i => i.ServicoId).ToList());
}
