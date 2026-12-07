using System.Text.RegularExpressions;
using Barbershop.Api.Dtos;
using Barbershop.Api.Exceptions;
using Barbershop.Api.Models;
using Barbershop.Api.Repositories;
using SkiaSharp;

namespace Barbershop.Api.Services;

public class BarbeariaService(
    IBarbeariaRepository barbearias,
    IProfissionalRepository profissionais,
    IServicoRepository servicos,
    IAgendaRepository agendas,
    IEnderecoService enderecos,
    IImagemStorage imagens,
    IAvaliacaoRepository avaliacoes,
    ILogger<BarbeariaService> logger)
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
        var resumos = await avaliacoes.ResumosAsync(CancellationToken.None);

        if (latitude is null || longitude is null)
        {
            return lista
                .Select(b => BarbeariaResumoResponse.De(b, null, barbeiros.GetValueOrDefault(b.Id), imagens.Url, resumos.GetValueOrDefault(b.Id)))
                .ToList();
        }

        return lista
            .Select(b => (Barbearia: b, Distancia: DistanciaKm(latitude.Value, longitude.Value, b.Latitude, b.Longitude)))
            .Where(x => x.Distancia <= raioKm)
            .OrderBy(x => x.Distancia)
            .Select(x => BarbeariaResumoResponse.De(x.Barbearia, Math.Round(x.Distancia, 2), barbeiros.GetValueOrDefault(x.Barbearia.Id), imagens.Url, resumos.GetValueOrDefault(x.Barbearia.Id)))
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

        return BarbeariaDetalheResponse.De(barbearia, barbeiros, servicosAtivos, imagens.Url);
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
        await agendas.ExecutarSerializavelAsync(async () =>
        {
            var barbearia = await BuscarImagensDoDonoAsync(id, donoId);
            ValidarLimiteImagens(barbearia);
            await barbearias.AdicionarImagemAsync(new ImagemBarbearia { BarbeariaId = id, Url = request.Url, Ordem = ProximaOrdem(barbearia) });
            return true;
        });
    }

    public async Task EnviarImagemAsync(int id, IFormFile arquivo, int donoId)
    {
        var barbearia = await BuscarImagensDoDonoAsync(id, donoId);
        ValidarLimiteImagens(barbearia);
        if (arquivo.Length <= 0 || arquivo.Length > 5 * 1024 * 1024)
            throw new ValidacaoException("A imagem deve ter até 5 MB.");

        await using var conteudo = new MemoryStream();
        await arquivo.CopyToAsync(conteudo);
        var dados = conteudo.ToArray();
        using var codec = SKCodec.Create(new MemoryStream(dados));
        var (tipo, extensao) = codec?.EncodedFormat switch
        {
            SKEncodedImageFormat.Png => ("image/png", "png"),
            SKEncodedImageFormat.Jpeg => ("image/jpeg", "jpg"),
            SKEncodedImageFormat.Webp => ("image/webp", "webp"),
            _ => (null, null)
        };
        if (codec is null || tipo is null || arquivo.ContentType != tipo)
            throw new ValidacaoException("Envie uma imagem PNG, JPG ou WebP válida.");
        if ((long)codec.Info.Width * codec.Info.Height > 40_000_000)
            throw new ValidacaoException("A imagem deve ter no máximo 40 megapixels.");
        using var bitmap = new SKBitmap(codec.Info.Width, codec.Info.Height);
        if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success)
            throw new ValidacaoException("Envie uma imagem PNG, JPG ou WebP válida.");

        var chave = $"barbearias/{id}/{Guid.NewGuid():N}.{extensao}";
        conteudo.Position = 0;
        await imagens.EnviarAsync(chave, conteudo, tipo);
        try
        {
            await agendas.ExecutarSerializavelAsync(async () =>
            {
                var atual = await BuscarImagensDoDonoAsync(id, donoId);
                ValidarLimiteImagens(atual);
                await barbearias.AdicionarImagemAsync(new ImagemBarbearia { BarbeariaId = id, Url = ImagemStorage.Referencia(chave), Ordem = ProximaOrdem(atual) });
                return true;
            });
        }
        catch
        {
            try
            {
                await imagens.RemoverAsync(chave);
            }
            catch (Exception erro)
            {
                logger.LogError(erro, "Não foi possível remover imagem enviada após falha ao salvar a barbearia {BarbeariaId}", id);
            }
            throw;
        }
    }

    public async Task DefinirImagemPrincipalAsync(int id, int imagemId, int donoId)
    {
        await agendas.ExecutarSerializavelAsync(async () =>
        {
            var barbearia = await BuscarImagensDoDonoAsync(id, donoId);
            var escolhida = barbearia.Imagens.FirstOrDefault(i => i.Id == imagemId)
                ?? throw new NaoEncontradoException("Imagem não encontrada.");
            var ordenadas = barbearia.Imagens.OrderBy(i => i.Ordem).ThenBy(i => i.Id).ToList();
            ordenadas.Remove(escolhida);
            ordenadas.Insert(0, escolhida);
            for (var i = 0; i < ordenadas.Count; i++)
                ordenadas[i].Ordem = i;
            await barbearias.SalvarAsync();
            return true;
        });
    }

    public async Task RemoverImagemAsync(int id, int imagemId, int donoId)
    {
        var chave = await agendas.ExecutarSerializavelAsync(async () =>
        {
            var barbearia = await BuscarImagensDoDonoAsync(id, donoId);
            var imagem = barbearia.Imagens.FirstOrDefault(i => i.Id == imagemId)
                ?? throw new NaoEncontradoException("Imagem não encontrada.");
            await barbearias.RemoverImagemAsync(imagem);
            return ImagemStorage.Chave(imagem.Url);
        });
        if (chave is null) return;
        try
        {
            await imagens.RemoverAsync(chave);
        }
        catch (Exception erro)
        {
            logger.LogError(erro, "Falha ao remover arquivo da imagem {ImagemId} da barbearia {BarbeariaId}", imagemId, id);
            throw new ServicoIndisponivelException("A foto foi removida do anúncio, mas não foi possível removê-la do armazenamento.");
        }
    }

    private async Task<Barbearia> BuscarImagensDoDonoAsync(int id, int donoId) =>
        await barbearias.BuscarDoDonoComImagensAsync(id, donoId)
            ?? throw new NaoEncontradoException("Barbearia não encontrada.");

    private static void ValidarLimiteImagens(Barbearia barbearia)
    {
        if (barbearia.Imagens.Count >= 5)
            throw new ValidacaoException("A barbearia pode ter no máximo 5 imagens.");
    }

    private static int ProximaOrdem(Barbearia barbearia) =>
        barbearia.Imagens.Count == 0 ? 0 : barbearia.Imagens.Max(i => i.Ordem) + 1;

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
