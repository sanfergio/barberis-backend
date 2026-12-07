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
            template_params = new { email, passcode = codigo }
        };

        var resposta = await http.PostAsJsonAsync("https://api.emailjs.com/api/v1.0/email/send", corpo);
        resposta.EnsureSuccessStatusCode();
    }

    public async Task EnviarLembreteAsync(LembreteEmail lembrete)
    {
        var templateId = configuracao["EmailJs:ReminderTemplateId"];
        if (string.IsNullOrWhiteSpace(templateId))
        {
            throw new InvalidOperationException("Configure EmailJs:ReminderTemplateId para enviar lembretes.");
        }

        var corpo = new
        {
            service_id = configuracao["EmailJs:ServiceId"],
            template_id = templateId,
            user_id = configuracao["EmailJs:PublicKey"],
            accessToken = configuracao["EmailJs:PrivateKey"],
            template_params = new
            {
                email = lembrete.Email,
                nome_cliente = lembrete.NomeCliente,
                nome_barbearia = lembrete.NomeBarbearia,
                nome_profissional = lembrete.NomeProfissional,
                data_hora = lembrete.DataHora,
                servicos = lembrete.Servicos,
                titulo = lembrete.Titulo,
                mensagem = lembrete.Mensagem,
                data_hora_anterior = lembrete.DataHoraAnterior,
                nome_agendado = lembrete.NomeAgendado
            }
        };

        var resposta = await http.PostAsJsonAsync("https://api.emailjs.com/api/v1.0/email/send", corpo);
        resposta.EnsureSuccessStatusCode();
    }
}
