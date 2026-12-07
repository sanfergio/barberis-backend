using System.Net;
using System.Net.Http.Json;

namespace Barbershop.Api.Tests;

public class AuthRateLimitTests(BarbeariaWebApplicationFactory factory) : IClassFixture<BarbeariaWebApplicationFactory>
{
    [Fact]
    public async Task ValidacaoCodigo_ExcedeLimitePorIp_Retorna429()
    {
        var anonimo = factory.CreateClient();
        HttpResponseMessage? resposta = null;
        for (var tentativa = 0; tentativa < 61; tentativa++)
        {
            resposta = await anonimo.PostAsJsonAsync("/api/auth/cliente/login", new
            {
                email = "inexistente@teste.com",
                codigo = "0000"
            });
        }

        Assert.NotNull(resposta);
        Assert.Equal(HttpStatusCode.TooManyRequests, resposta.StatusCode);
    }
}
