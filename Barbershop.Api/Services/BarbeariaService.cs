using System.Text.RegularExpressions;
using Barbershop.Api.Dtos;
using Barbershop.Api.Exceptions;
using Barbershop.Api.Models;
using Barbershop.Api.Repositories;

namespace Barbershop.Api.Services;

public class BarbeariaService(
    IBarbeariaRepository barbearias,
    IProfissionalRepository profissionais,
    IServicoRepository servicos,
    IAgendaRepository agendas,
    IEnderecoService enderecos)
{
    private const double RaioTerraKm = 6371;
    private static readonly Regex NicknameValido = new(@"^[a-z0-9._]{3,30}$");

    public async Task<List<BarbeariaResumoResponse>> BuscarAsync(double? latitude, double? longitude, double raioKm)
    {
        if (raioKm <= 0)
        {
            throw new ValidacaoException("O raio deve ser maior que zero.");
        }

        var barbeiros = (await profissionais.ListarAtivosAsync())
            .GroupBy(p => p.BarbeariaId)
            .ToDictionary(g => g.Key, g => g.Count());
        var lista = await barbearias.ListarAsync();

        if (latitude is null || longitude is null)
        {
            return lista
                .Select(b => BarbeariaResumoResponse.De(b, null, barbeiros.GetValueOrDefault(b.Id)))
                .ToList();
        }

        return lista
            .Select(b => (Barbearia: b, Distancia: DistanciaKm(latitude.Value, longitude.Value, b.Latitude, b.Longitude)))
            .Where(x => x.Distancia <= raioKm)
            .OrderBy(x => x.Distancia)
            .Select(x => BarbeariaResumoResponse.De(x.Barbearia, Math.Round(x.Distancia, 2), barbeiros.GetValueOrDefault(x.Barbearia.Id)))
            .ToList();
    }

    public async Task<BarbeariaDetalheResponse> DetalharAsync(int id)
    {
        var barbearia = await barbearias.BuscarComPerfilAsync(id)
            ?? throw new NaoEncontradoException("Barbearia não encontrada.");

        if (!barbearia.AdsStatus)
            throw new NaoEncontradoException("Barbearia não encontrada.");
        return await MontarDetalheAsync(barbearia);
    }

    public async Task<BarbeariaDetalheResponse> DetalharPorNicknameAsync(string nickname)
    {
        var barbearia = await barbearias.BuscarComPerfilPorNicknameAsync(NormalizarNickname(nickname))
            ?? throw new NaoEncontradoException("Barbearia não encontrada.");

        if (!barbearia.AdsStatus)
            throw new NaoEncontradoException("Barbearia não encontrada.");
        return await MontarDetalheAsync(barbearia);
    }

    public async Task<BarbeariaDetalheResponse> DetalharDoDonoAsync(int id, int donoId)
    {
        await BuscarDoDonoAsync(id, donoId);
        var barbearia = await barbearias.BuscarComPerfilAsync(id)
            ?? throw new NaoEncontradoException("Barbearia não encontrada.");
        return await MontarDetalheAsync(barbearia);
    }

    private async Task<BarbeariaDetalheResponse> MontarDetalheAsync(Barbearia barbearia)
    {
        var barbeiros = await profissionais.ListarAtivosDaBarbeariaAsync(barbearia.Id);
        var servicosAtivos = await servicos.ListarAtivosDaBarbeariaAsync(barbearia.Id);

        return BarbeariaDetalheResponse.De(barbearia, barbeiros, servicosAtivos);
    }

    public async Task<List<BarbeariaResponse>> MinhasAsync(int donoId) =>
        (await barbearias.ListarDoDonoAsync(donoId))
            .Select(BarbeariaResponse.De)
            .ToList();

    public async Task<BarbeariaResponse> CriarAsync(BarbeariaRequest request, int donoId)
    {
        var nickname = NormalizarNickname(request.Nickname);
        await ValidarNicknameDisponivelAsync(nickname, null);
        var endereco = await enderecos.ValidarAsync(request.Cep, request.Numero, request.Complemento);

        var barbearia = new Barbearia
        {
            Nome = request.Nome,
            Nickname = nickname,
            Endereco = endereco.Endereco,
            EnderecoValidado = true,
            Latitude = endereco.Latitude,
            Longitude = endereco.Longitude,
            BarbeiroId = donoId
        };
        await barbearias.AdicionarAsync(barbearia);

        return BarbeariaResponse.De(barbearia);
    }

    public async Task<ProfissionalResponse> AdicionarProfissionalAsync(int id, ProfissionalRequest request, int donoId)
    {
        await BuscarDoDonoAsync(id, donoId);

        var nome = request.Nome.Trim();
        if (nome.Length == 0)
        {
            throw new ValidacaoException("Informe o nome do barbeiro.");
        }
        var profissional = new Profissional { BarbeariaId = id, Nome = nome };
        await profissionais.AdicionarAsync(profissional);

        return ProfissionalResponse.De(profissional);
    }

    public async Task<ProfissionalResponse> AtualizarProfissionalAsync(int barbeariaId, int profissionalId, ProfissionalRequest request, int donoId)
    {
        var profissional = await BuscarProfissionalDoDonoAsync(barbeariaId, profissionalId, donoId);
        var nome = request.Nome.Trim();
        if (nome.Length == 0)
        {
            throw new ValidacaoException("Informe o nome do barbeiro.");
        }
        profissional.Nome = nome;
        await profissionais.SalvarAsync();
        return ProfissionalResponse.De(profissional);
    }

    public async Task RemoverProfissionalAsync(int barbeariaId, int profissionalId, int donoId)
    {
        await agendas.ExecutarSerializavelAsync(async () =>
        {
            var profissional = await BuscarProfissionalDoDonoAsync(barbeariaId, profissionalId, donoId);
            var agendamentos = await agendas.ListarConfirmadosDoProfissionalAsync(profissionalId);
            if (agendamentos.Any(a => a.DataHoraFim > DateTimeOffset.UtcNow))
            {
                throw new ConflitoException("O barbeiro possui agendamentos confirmados. Peça aos clientes para cancelar ou remarcar antes de removê-lo.");
            }
            profissional.Ativo = false;
            await profissionais.SalvarAsync();
            return true;
        });
    }

    public async Task AtualizarPerfilAsync(int id, BarbeariaPerfilRequest request, int donoId)
    {
        var barbearia = await BuscarDoDonoAsync(id, donoId);

        if (!TimeOnly.TryParseExact(request.HoraAbertura, "HH:mm", out var abertura) || !TimeOnly.TryParseExact(request.HoraFechamento, "HH:mm", out var fechamento))
        {
            throw new ValidacaoException("Horário inválido. Use o formato HH:mm.");
        }

        if (fechamento <= abertura)
        {
            throw new ValidacaoException("O fechamento deve ser posterior à abertura.");
        }

        var nickname = NormalizarNickname(request.Nickname);
        await ValidarNicknameDisponivelAsync(nickname, id);

        EnderecoValidado? endereco = null;
        if (request.Endereco != barbearia.Endereco || request.Cep is not null)
        {
            endereco = await enderecos.ValidarAsync(request.Cep, request.Numero, request.Complemento);
            barbearia.EnderecoValidado = true;
        }
        if (request.Nome is not null)
        {
            if (string.IsNullOrWhiteSpace(request.Nome))
            {
                throw new ValidacaoException("Informe o nome da barbearia.");
            }
            barbearia.Nome = request.Nome.Trim();
        }
        barbearia.Nickname = nickname;
        barbearia.Descricao = request.Descricao;
        if (endereco is not null)
        {
            barbearia.Endereco = endereco.Endereco;
            barbearia.Latitude = endereco.Latitude;
            barbearia.Longitude = endereco.Longitude;
        }
        barbearia.HoraAbertura = abertura;
        barbearia.HoraFechamento = fechamento;
        await barbearias.SalvarAsync();
    }

    public async Task AdicionarImagemAsync(int id, ImagemRequest request, int donoId)
    {
        await BuscarDoDonoAsync(id, donoId);

        await barbearias.AdicionarImagemAsync(new ImagemBarbearia { BarbeariaId = id, Url = request.Url, Ordem = request.Ordem });
    }

    private async Task<Barbearia> BuscarDoDonoAsync(int id, int donoId) =>
        await barbearias.BuscarDoDonoAsync(id, donoId)
            ?? throw new NaoEncontradoException("Barbearia não encontrada.");

    private async Task<Profissional> BuscarProfissionalDoDonoAsync(int barbeariaId, int profissionalId, int donoId)
    {
        var profissional = await profissionais.BuscarDoDonoAsync(profissionalId, donoId);
        if (profissional is null || profissional.BarbeariaId != barbeariaId || !profissional.Ativo)
        {
            throw new NaoEncontradoException("Barbeiro não encontrado.");
        }
        return profissional;
    }

    private async Task ValidarNicknameDisponivelAsync(string nickname, int? barbeariaId)
    {
        if (!NicknameValido.IsMatch(nickname))
        {
            throw new ValidacaoException("O @ deve ter de 3 a 30 caracteres: letras minúsculas, números, ponto ou underline.");
        }

        var existente = await barbearias.BuscarPorNicknameAsync(nickname);
        if (existente is not null && existente.Id != barbeariaId)
        {
            throw new ConflitoException("Este @ já está em uso.");
        }
    }

    private static string NormalizarNickname(string nickname) =>
        nickname.Trim().TrimStart('@').ToLowerInvariant();

    private static double DistanciaKm(double lat1, double lon1, double lat2, double lon2)
    {
        var dLat = (lat2 - lat1) * Math.PI / 180;
        var dLon = (lon2 - lon1) * Math.PI / 180;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
            + Math.Cos(lat1 * Math.PI / 180) * Math.Cos(lat2 * Math.PI / 180) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * RaioTerraKm * Math.Asin(Math.Sqrt(a));
    }
}
