namespace Barbershop.Api.Dtos;

public sealed record NotificacaoParceiroResponse(
    int Id,
    string Tipo,
    string Barbearia,
    string Cliente,
    string Profissional,
    List<string> Servicos,
    DateTimeOffset DataHora,
    DateTimeOffset? DataHoraAnterior,
    DateTimeOffset CriadoEm,
    bool Lida);
