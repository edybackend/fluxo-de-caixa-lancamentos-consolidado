using Lancamentos.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Lancamentos.Api;

/// <summary>
/// Trata os erros em um lugar só: regra de negócio violada vira 400;
/// qualquer outro erro vira 500, sem expor detalhes internos.
/// </summary>
public class TratamentoDeErros(ILogger<TratamentoDeErros> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var problema = exception is RegraDeNegocioException
            ? new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Regra de negócio violada", Detail = exception.Message }
            : new ProblemDetails { Status = StatusCodes.Status500InternalServerError, Title = "Erro inesperado" };

        if (problema.Status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Erro inesperado ao processar a requisição.");

        httpContext.Response.StatusCode = problema.Status!.Value;
        await httpContext.Response.WriteAsJsonAsync(problema, cancellationToken);

        return true;
    }
}
