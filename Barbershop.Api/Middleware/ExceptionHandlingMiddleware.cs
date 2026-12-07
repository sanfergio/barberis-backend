using Barbershop.Api.Exceptions;

namespace Barbershop.Api.Middleware;

public class ExceptionHandlingMiddleware(RequestDelegate proximo, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext contexto)
    {
        try
        {
            await proximo(contexto);
        }
        catch (Exception excecao)
        {
            var (status, mensagem) = Mapear(excecao);
            if (status == StatusCodes.Status500InternalServerError)
            {
                logger.LogError(excecao, "Erro não tratado na requisição {Metodo} {Caminho}", contexto.Request.Method, contexto.Request.Path);
            }

            contexto.Response.StatusCode = status;
            await contexto.Response.WriteAsJsonAsync(new { mensagem });
        }
    }

    private static (int Status, string Mensagem) Mapear(Exception excecao) => excecao switch
    {
        ValidacaoException => (StatusCodes.Status400BadRequest, excecao.Message),
        NaoAutorizadoException => (StatusCodes.Status401Unauthorized, excecao.Message),
        ProibidoException => (StatusCodes.Status403Forbidden, excecao.Message),
        NaoEncontradoException => (StatusCodes.Status404NotFound, excecao.Message),
        ConflitoException => (StatusCodes.Status409Conflict, excecao.Message),
        ServicoIndisponivelException => (StatusCodes.Status503ServiceUnavailable, excecao.Message),
        _ => (StatusCodes.Status500InternalServerError, "Erro interno do servidor.")
    };
}
