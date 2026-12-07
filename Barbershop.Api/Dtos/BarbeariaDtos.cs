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
    int QuantidadeBarbeiros,
    string? FotoPerfil,
    double? MediaAvaliacoes,
    int QuantidadeAvaliacoes)
{
    public static BarbeariaResumoResponse De(Barbearia barbearia, double? distanciaKm, int quantidadeBarbeiros, Func<string, string> urlImagem, ResumoAvaliacoes? avaliacoes) => new(
        barbearia.Id,
        barbearia.Nome,
        barbearia.Nickname,
        barbearia.Endereco,
        barbearia.Latitude,
        barbearia.Longitude,
        distanciaKm,
        quantidadeBarbeiros,
        barbearia.Imagens.OrderBy(i => i.Ordem).ThenBy(i => i.Id).Select(i => urlImagem(i.Url)).FirstOrDefault(),
        avaliacoes is null ? null : Math.Round(avaliacoes.Media, 1),
        avaliacoes?.Quantidade ?? 0);
}

public record ImagemBarbeariaResponse(int Id, string Url, bool Principal);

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
    bool EnderecoValidado,
    List<ImagemBarbeariaResponse> Fotos)
{
    public static BarbeariaDetalheResponse De(Barbearia barbearia, List<Profissional> profissionais, List<Servico> servicos, Func<string, string> urlImagem)
    {
        var fotos = barbearia.Imagens.OrderBy(i => i.Ordem).ThenBy(i => i.Id)
            .Select((imagem, indice) => new ImagemBarbeariaResponse(imagem.Id, urlImagem(imagem.Url), indice == 0)).ToList();
        return new(
        barbearia.Id,
        barbearia.Nome,
        barbearia.Nickname,
        barbearia.Descricao,
        barbearia.Endereco,
        barbearia.Latitude,
        barbearia.Longitude,
        barbearia.HoraAbertura.ToString("HH:mm"),
        barbearia.HoraFechamento.ToString("HH:mm"),
        fotos.Select(i => i.Url).ToList(),
        profissionais.Select(ProfissionalResponse.De).ToList(),
        servicos.Select(ServicoResponse.De).ToList(),
        barbearia.AdsStatus,
        barbearia.EnderecoValidado,
        fotos);
    }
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
