using System.Net.Http.Json;

namespace Barbershop.Api.Services;

public class EmailJsService(HttpClient http, IConfiguration configuracao) : IEmailService
{
    public async Task EnviarCodigoAsync(string email, string codigo)
    {
        var corpo = new
        {
            service_id = configuracao["EmailJs:ServiceId"],
            template_id = configuracao["EmailJs:TemplateId"],
            user_id = configuracao["EmailJs:PublicKey"],
            accessToken = configuracao["EmailJs:PrivateKey"],
            template_params = new { to_email = email, codigo }
        };

        var resposta = await http.PostAsJsonAsync("https://api.emailjs.com/api/v1.0/email/send", corpo);
        resposta.EnsureSuccessStatusCode();
    }
}
