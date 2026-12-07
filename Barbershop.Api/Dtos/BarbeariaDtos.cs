using System.ComponentModel.DataAnnotations;
using Barbershop.Api.Models;

namespace Barbershop.Api.Dtos;

public record BarbeariaRequest(
    [Required, StringLength(80)] string Nome,
    [Required, StringLength(31)] string Nickname,
    [Required, StringLength(160)] string Endereco,
    [Range(-90, 90)] double Latitude,
    [Range(-180, 180)] double Longitude,
    string? Cep = null,
    string? Numero = null,
    string? Complemento = null);

public record BarbeariaResponse(int Id, string Nome, string Nickname, string Endereco, double Latitude, double Longitude, bool AdsStatus)
{
    public static BarbeariaResponse De(Barbearia barbearia) =>
        new(barbearia.Id, barbearia.Nome, barbearia.Nickname, barbearia.Endereco, barbearia.Latitude, barbearia.Longitude, barbearia.AdsStatus);
}

public record BarbeariaResumoResponse(
    int Id,
    string Nome,
    string Nickname,
    string Endereco,
    double Latitude,
    double Longitude,
    double? DistanciaKm,
    int QuantidadeBarbeiros)
{
    public static BarbeariaResumoResponse De(Barbearia barbearia, double? distanciaKm, int quantidadeBarbeiros) => new(
        barbearia.Id,
        barbearia.Nome,
        barbearia.Nickname,
        barbearia.Endereco,
        barbearia.Latitude,
        barbearia.Longitude,
        distanciaKm,
        quantidadeBarbeiros);
}

public record BarbeariaDetalheResponse(
    int Id,
    string Nome,
    string Nickname,
    string Descricao,
    string Endereco,
    double Latitude,
    double Longitude,
    string HoraAbertura,
    string HoraFechamento,
    List<string> Imagens,
    List<ProfissionalResponse> Barbeiros,
    List<ServicoResponse> Servicos,
    bool AdsStatus,
    bool EnderecoValidado)
{
    public static BarbeariaDetalheResponse De(Barbearia barbearia, List<Profissional> profissionais, List<Servico> servicos) => new(
        barbearia.Id,
        barbearia.Nome,
        barbearia.Nickname,
        barbearia.Descricao,
        barbearia.Endereco,
        barbearia.Latitude,
        barbearia.Longitude,
        barbearia.HoraAbertura.ToString("HH:mm"),
        barbearia.HoraFechamento.ToString("HH:mm"),
        barbearia.Imagens.OrderBy(i => i.Ordem).Select(i => i.Url).ToList(),
        profissionais.Select(ProfissionalResponse.De).ToList(),
        servicos.Select(ServicoResponse.De).ToList(),
        barbearia.AdsStatus,
        barbearia.EnderecoValidado);
}

public record BarbeariaPerfilRequest(
    [Required, StringLength(31)] string Nickname,
    [Required, StringLength(500)] string Descricao,
    [Required, StringLength(160)] string Endereco,
    [Required, RegularExpression(@"^\d{2}:\d{2}$")] string HoraAbertura,
    [Required, RegularExpression(@"^\d{2}:\d{2}$")] string HoraFechamento,
    [StringLength(80, MinimumLength = 1)] string? Nome = null,
    string? Cep = null,
    string? Numero = null,
    string? Complemento = null);

public record ImagemRequest([Required, Url, StringLength(500)] string Url, int Ordem);

public record ProfissionalRequest([Required, StringLength(80)] string Nome);

public record ProfissionalResponse(int Id, int BarbeariaId, string Nome, bool Ativo)
{
    public static ProfissionalResponse De(Profissional profissional) =>
        new(profissional.Id, profissional.BarbeariaId, profissional.Nome, profissional.Ativo);
}
