using System.ComponentModel.DataAnnotations;

namespace Barbershop.Api.Dtos;

public sealed record AvaliacaoRequest(
    [Range(1, int.MaxValue)] int ProfissionalId,
    [Range(1, 5)] int Nota,
    [Required, StringLength(500, MinimumLength = 1)] string Comentario);

public sealed record AvaliacaoResponse(int Id, string Autor, int ProfissionalId, string Profissional, int Nota, string Comentario, DateTimeOffset CriadaEm);

public sealed record ResumoAvaliacoes(int BarbeariaId, double Media, int Quantidade);
