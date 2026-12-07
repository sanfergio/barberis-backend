namespace Barbershop.Api.Services;

public interface IEmailService
{
    Task EnviarCodigoAsync(string email, string codigo);
}
