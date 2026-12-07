using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Barbershop.Api.Exceptions;

namespace Barbershop.Api.Services;

public interface IImagemStorage
{
    Task EnviarAsync(string chave, Stream arquivo, string tipo);
    Task RemoverAsync(string chave);
    string Url(string valor);
}

public sealed class ImagemStorage(IConfiguration configuracao) : IImagemStorage
{
    private const string Prefixo = "neon://uploads/";
    private const string Bucket = "uploads";

    public async Task EnviarAsync(string chave, Stream arquivo, string tipo)
    {
        using var cliente = CriarCliente();
        await cliente.PutObjectAsync(new PutObjectRequest
        {
            BucketName = Bucket,
            Key = chave,
            InputStream = arquivo,
            ContentType = tipo,
            AutoCloseStream = false
        });
    }

    public async Task RemoverAsync(string chave)
    {
        using var cliente = CriarCliente();
        await cliente.DeleteObjectAsync(Bucket, chave);
    }

    public string Url(string valor)
    {
        if (!valor.StartsWith(Prefixo, StringComparison.Ordinal))
            return valor;
        using var cliente = CriarCliente();
        return cliente.GetPreSignedURL(new GetPreSignedUrlRequest
        {
            BucketName = Bucket,
            Key = valor[Prefixo.Length..],
            Expires = DateTime.UtcNow.AddHours(1)
        });
    }

    public static string Referencia(string chave) => Prefixo + chave;

    public static string? Chave(string valor) =>
        valor.StartsWith(Prefixo, StringComparison.Ordinal) ? valor[Prefixo.Length..] : null;

    private AmazonS3Client CriarCliente()
    {
        var chave = configuracao["AWS_ACCESS_KEY_ID"];
        var segredo = configuracao["AWS_SECRET_ACCESS_KEY"];
        var endpoint = configuracao["AWS_ENDPOINT_URL_S3"];
        var regiao = configuracao["AWS_REGION"];
        if (string.IsNullOrWhiteSpace(chave) || string.IsNullOrWhiteSpace(segredo)
            || string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(regiao))
            throw new ServicoIndisponivelException("O armazenamento de imagens não está configurado.");

        return new AmazonS3Client(new BasicAWSCredentials(chave, segredo), new AmazonS3Config
        {
            ServiceURL = endpoint,
            AuthenticationRegion = regiao,
            ForcePathStyle = true
        });
    }
}
