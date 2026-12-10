using Lancamentos.Application;
using Microsoft.AspNetCore.Mvc;

namespace Lancamentos.Api.Controllers;

[ApiController]
[Route("api/lancamentos")]
public class LancamentosController(ILancamentoService servico) : ControllerBase
{
    /// <summary>Registra um crédito ou débito.</summary>
    [HttpPost]
    [ProducesResponseType<LancamentoResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Registrar(RegistrarLancamentoRequest request, CancellationToken cancellationToken)
    {
        var lancamento = await servico.RegistrarAsync(request, cancellationToken);

        return CreatedAtAction(nameof(ObterPorId), new { id = lancamento.Id }, lancamento);
    }

    /// <summary>Busca um lançamento pelo código.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<LancamentoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorId(Guid id, CancellationToken cancellationToken)
    {
        var lancamento = await servico.ObterPorIdAsync(id, cancellationToken);

        return lancamento is null ? NotFound() : Ok(lancamento);
    }

    /// <summary>Lista os lançamentos de um dia (formato da data: AAAA-MM-DD).</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<LancamentoResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarPorData([FromQuery] DateOnly data, CancellationToken cancellationToken)
    {
        return Ok(await servico.ListarPorDataAsync(data, cancellationToken));
    }
}
