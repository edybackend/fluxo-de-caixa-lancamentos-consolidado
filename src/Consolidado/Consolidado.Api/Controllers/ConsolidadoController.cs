using Consolidado.Application;
using Microsoft.AspNetCore.Mvc;

namespace Consolidado.Api.Controllers;

[ApiController]
[Route("api/consolidado")]
public class ConsolidadoController(ISaldoDiarioConsulta consulta) : ControllerBase
{
    /// <summary>Saldo consolidado de um dia (formato da data: AAAA-MM-DD).</summary>
    [HttpGet("{data}")]
    [ProducesResponseType<SaldoDiarioResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ObterSaldoDoDia(DateOnly data, CancellationToken cancellationToken)
    {
        return Ok(await consulta.ObterAsync(data, cancellationToken));
    }
}
