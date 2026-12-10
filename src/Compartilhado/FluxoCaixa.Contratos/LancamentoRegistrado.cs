namespace FluxoCaixa.Contratos;

/// <summary>
/// Aviso enviado pela aplicação de Lançamentos sempre que um lançamento é registrado.
/// É a única coisa que as duas aplicações conhecem uma da outra.
/// </summary>
public record LancamentoRegistrado(Guid LancamentoId, DateOnly Data, string Tipo, decimal Valor);
