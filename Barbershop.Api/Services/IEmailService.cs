namespace Barbershop.Api.Services;

public interface IEmailService
{
    Task EnviarCodigoAsync(string email, string codigo);
    Task EnviarLembreteAsync(LembreteEmail lembrete);
}

public sealed record LembreteEmail(
    string Email,
    string NomeCliente,
    string NomeBarbearia,
    string NomeProfissional,
    string DataHora,
    string Servicos,
    string Titulo,
    string Mensagem,
    string DataHoraAnterior,
    string NomeAgendado = "");
