using Lancamentos.Domain;

namespace Lancamentos.Application;

public record RegistrarLancamentoRequest(DateOnly Data, TipoLancamento Tipo, decimal Valor, string? Descricao);

public record LancamentoResponse(Guid Id, DateOnly Data, TipoLancamento Tipo, decimal Valor, string? Descricao, DateTime CriadoEm)
{
    public static LancamentoResponse De(Lancamento lancamento) =>
        new(lancamento.Id, lancamento.Data, lancamento.Tipo, lancamento.Valor, lancamento.Descricao, lancamento.CriadoEm);
}
