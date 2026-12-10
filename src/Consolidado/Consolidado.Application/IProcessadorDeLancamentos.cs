using FluxoCaixa.Contratos;

namespace Consolidado.Application;

public interface IProcessadorDeLancamentos
{
    Task ProcessarAsync(LancamentoRegistrado aviso, CancellationToken cancellationToken);
}
