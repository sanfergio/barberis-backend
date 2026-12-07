using System.Text.RegularExpressions;
using System.Text.Json;
using System.Globalization;
using Barbershop.Api.Exceptions;

namespace Barbershop.Api.Services;

public interface IEnderecoService
{
    Task<EnderecoValidado> ValidarAsync(string? cep, string? numero, string? complemento);
}

public sealed record EnderecoValidado(string Endereco, double Latitude, double Longitude);

public class EnderecoService(HttpClient http, ILogger<EnderecoService> logger) : IEnderecoService
{
    public async Task<EnderecoValidado> ValidarAsync(string? cep, string? numero, string? complemento)
    {
        if (cep is null || !Regex.IsMatch(cep, @"^\d{5}-?\d{3}$") || string.IsNullOrWhiteSpace(numero) || numero.Trim().Length > 20 || (complemento?.Trim().Length ?? 0) > 80)
            throw new ValidacaoException("Informe um CEP válido e o número do endereço.");

        var digitos = cep.Replace("-", "");
        ViaCepResposta? resposta;
        try
        {
            resposta = await http.GetFromJsonAsync<ViaCepResposta>($"https://viacep.com.br/ws/{digitos}/json/");
        }
        catch (Exception excecao) when (excecao is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogWarning(excecao, "Não foi possível consultar o ViaCEP");
            throw new ServicoIndisponivelException("Não foi possível validar o endereço agora. Tente novamente.");
        }
        if (resposta is null || resposta.Erro || string.IsNullOrWhiteSpace(resposta.Logradouro) || string.IsNullOrWhiteSpace(resposta.Bairro) || string.IsNullOrWhiteSpace(resposta.Localidade) || string.IsNullOrWhiteSpace(resposta.Uf))
            throw new ValidacaoException("CEP não encontrado ou incompleto. Informe um CEP específico do endereço.");

        var adicional = string.IsNullOrWhiteSpace(complemento) ? "" : $", {complemento.Trim()}";
        var endereco = $"{resposta.Logradouro}, {numero.Trim()}{adicional} - {resposta.Bairro}, {resposta.Localidade}/{resposta.Uf} - CEP {digitos[..5]}-{digitos[5..]}";
        if (endereco.Length > 160)
            throw new ValidacaoException("O endereço completo deve ter até 160 caracteres.");
        BrasilCepResposta? localizacao;
        try
        {
            localizacao = await http.GetFromJsonAsync<BrasilCepResposta>($"https://brasilapi.com.br/api/cep/v2/{digitos}");
        }
        catch (Exception excecao) when (excecao is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogWarning(excecao, "Não foi possível consultar a localização do CEP");
            throw new ServicoIndisponivelException("Não foi possível localizar o endereço agora. Tente novamente.");
        }

        var coordenadas = localizacao?.Location?.Coordinates;
        if (!double.TryParse(coordenadas?.Latitude, NumberStyles.Float, CultureInfo.InvariantCulture, out var latitude)
            || !double.TryParse(coordenadas?.Longitude, NumberStyles.Float, CultureInfo.InvariantCulture, out var longitude)
            || !double.IsFinite(latitude) || !double.IsFinite(longitude)
            || latitude is < -90 or > 90 || longitude is < -180 or > 180)
            throw new ServicoIndisponivelException("Não foi possível localizar este CEP. Tente novamente mais tarde.");

        return new EnderecoValidado(endereco, latitude, longitude);
    }

    private sealed record ViaCepResposta(bool Erro, string? Logradouro, string? Bairro, string? Localidade, string? Uf);
    private sealed record BrasilCepResposta(BrasilLocalizacao? Location);
    private sealed record BrasilLocalizacao(BrasilCoordenadas? Coordinates);
    private sealed record BrasilCoordenadas(string? Latitude, string? Longitude);
}
