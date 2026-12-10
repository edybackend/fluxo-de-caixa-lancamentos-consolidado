using Consolidado.Application;
using Consolidado.Domain;
using FluxoCaixa.Contratos;

namespace Consolidado.Tests.Unitarios;

public class ProcessadorDeLancamentosTests
{
    private static readonly DateOnly Hoje = new(2026, 12, 10);

    private readonly RepositorioEmMemoria _repositorio = new();
    private readonly ProcessadorDeLancamentos _processador;

    public ProcessadorDeLancamentosTests()
    {
        _processador = new ProcessadorDeLancamentos(_repositorio);
    }

    [Fact]
    public async Task Processar_PrimeiroLancamentoDoDia_CriaOSaldo()
    {
        await _processador.ProcessarAsync(Aviso(Hoje, "Credito", 100m), CancellationToken.None);

        var saldo = Assert.Single(_repositorio.Saldos.Values);
        Assert.Equal(100m, saldo.Saldo);
    }

    [Fact]
    public async Task Processar_VariosLancamentosDoMesmoDia_AcumulaNoMesmoSaldo()
    {
        await _processador.ProcessarAsync(Aviso(Hoje, "Credito", 100m), CancellationToken.None);
        await _processador.ProcessarAsync(Aviso(Hoje, "Debito", 40m), CancellationToken.None);

        var saldo = Assert.Single(_repositorio.Saldos.Values);
        Assert.Equal(100m, saldo.TotalCreditos);
        Assert.Equal(40m, saldo.TotalDebitos);
        Assert.Equal(60m, saldo.Saldo);
    }

    [Fact]
    public async Task Processar_LancamentosDeDiasDiferentes_MantemUmSaldoPorDia()
    {
        var ontem = Hoje.AddDays(-1);

        await _processador.ProcessarAsync(Aviso(Hoje, "Credito", 100m), CancellationToken.None);
        await _processador.ProcessarAsync(Aviso(ontem, "Credito", 7m), CancellationToken.None);

        Assert.Equal(100m, _repositorio.Saldos[Hoje].Saldo);
        Assert.Equal(7m, _repositorio.Saldos[ontem].Saldo);
    }

    [Fact]
    public async Task Processar_OMesmoAvisoDuasVezes_SomaUmaVezSo()
    {
        var aviso = Aviso(Hoje, "Credito", 100m);

        await _processador.ProcessarAsync(aviso, CancellationToken.None);
        await _processador.ProcessarAsync(aviso, CancellationToken.None);

        Assert.Equal(100m, _repositorio.Saldos[Hoje].Saldo);
    }

    [Fact]
    public async Task Processar_ComTipoInexistente_RecusaENaoGravaNada()
    {
        await Assert.ThrowsAsync<RegraDeNegocioException>(() =>
            _processador.ProcessarAsync(Aviso(Hoje, "Emprestimo", 100m), CancellationToken.None));

        Assert.Empty(_repositorio.Saldos);
    }

    [Fact]
    public async Task Processar_ComValorInvalido_RecusaENaoGravaNada()
    {
        await Assert.ThrowsAsync<RegraDeNegocioException>(() =>
            _processador.ProcessarAsync(Aviso(Hoje, "Credito", -1m), CancellationToken.None));

        Assert.Empty(_repositorio.Saldos);
    }

    private static LancamentoRegistrado Aviso(DateOnly data, string tipo, decimal valor) =>
        new(Guid.NewGuid(), data, tipo, valor);

    private class RepositorioEmMemoria : ISaldoDiarioRepository
    {
        public Dictionary<DateOnly, SaldoDiario> Saldos { get; } = [];
        private readonly HashSet<Guid> _processados = [];

        public Task<SaldoDiario?> ObterPorDataAsync(DateOnly data, CancellationToken cancellationToken) =>
            Task.FromResult(Saldos.GetValueOrDefault(data));

        public Task<bool> LancamentoJaProcessadoAsync(Guid lancamentoId, CancellationToken cancellationToken) =>
            Task.FromResult(_processados.Contains(lancamentoId));

        public Task SalvarAsync(SaldoDiario saldo, Guid lancamentoId, CancellationToken cancellationToken)
        {
            Saldos[saldo.Data] = saldo;
            _processados.Add(lancamentoId);
            return Task.CompletedTask;
        }
    }
}
