using Consolidado.Domain;

namespace Consolidado.Tests.Unitarios;

public class SaldoDiarioTests
{
    private static readonly DateOnly Hoje = new(2026, 12, 10);

    [Fact]
    public void Criar_ComecaZerado()
    {
        var saldo = SaldoDiario.Criar(Hoje);

        Assert.Equal(Hoje, saldo.Data);
        Assert.Equal(0m, saldo.TotalCreditos);
        Assert.Equal(0m, saldo.TotalDebitos);
        Assert.Equal(0m, saldo.Saldo);
    }

    [Fact]
    public void Aplicar_CreditosEDebitos_CalculaOSaldoDoDia()
    {
        var saldo = SaldoDiario.Criar(Hoje);

        saldo.Aplicar(TipoLancamento.Credito, 100m);
        saldo.Aplicar(TipoLancamento.Credito, 50.50m);
        saldo.Aplicar(TipoLancamento.Debito, 30m);

        Assert.Equal(150.50m, saldo.TotalCreditos);
        Assert.Equal(30m, saldo.TotalDebitos);
        Assert.Equal(120.50m, saldo.Saldo);
    }

    [Fact]
    public void Aplicar_DebitosMaioresQueCreditos_DeixaOSaldoNegativo()
    {
        var saldo = SaldoDiario.Criar(Hoje);

        saldo.Aplicar(TipoLancamento.Credito, 10m);
        saldo.Aplicar(TipoLancamento.Debito, 25m);

        Assert.Equal(-15m, saldo.Saldo);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Aplicar_ComValorZeroOuNegativo_Recusa(decimal valor)
    {
        var saldo = SaldoDiario.Criar(Hoje);

        Assert.Throws<RegraDeNegocioException>(() => saldo.Aplicar(TipoLancamento.Credito, valor));
        Assert.Equal(0m, saldo.Saldo);
    }

    [Fact]
    public void Aplicar_ComTipoInexistente_Recusa()
    {
        var saldo = SaldoDiario.Criar(Hoje);

        Assert.Throws<RegraDeNegocioException>(() => saldo.Aplicar((TipoLancamento)99, 10m));
    }

    [Fact]
    public void Criar_SemData_Recusa()
    {
        Assert.Throws<RegraDeNegocioException>(() => SaldoDiario.Criar(default));
    }
}
