using Lancamentos.Domain;

namespace Lancamentos.Tests.Unitarios;

public class LancamentoTests
{
    private static readonly DateOnly Hoje = new(2026, 12, 10);

    [Theory]
    [InlineData(TipoLancamento.Credito)]
    [InlineData(TipoLancamento.Debito)]
    public void Criar_ComDadosValidos_CriaOLancamento(TipoLancamento tipo)
    {
        var lancamento = Lancamento.Criar(Hoje, tipo, 150.75m, "Venda no balcão");

        Assert.NotEqual(Guid.Empty, lancamento.Id);
        Assert.Equal(Hoje, lancamento.Data);
        Assert.Equal(tipo, lancamento.Tipo);
        Assert.Equal(150.75m, lancamento.Valor);
        Assert.Equal("Venda no balcão", lancamento.Descricao);
    }

    [Fact]
    public void Criar_SemDescricao_CriaOLancamento()
    {
        var lancamento = Lancamento.Criar(Hoje, TipoLancamento.Credito, 10m, null);

        Assert.Null(lancamento.Descricao);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-150.75)]
    public void Criar_ComValorZeroOuNegativo_Recusa(decimal valor)
    {
        var erro = Assert.Throws<RegraDeNegocioException>(() =>
            Lancamento.Criar(Hoje, TipoLancamento.Credito, valor, null));

        Assert.Equal("O valor do lançamento deve ser maior que zero.", erro.Message);
    }

    [Fact]
    public void Criar_ComTipoInexistente_Recusa()
    {
        var erro = Assert.Throws<RegraDeNegocioException>(() =>
            Lancamento.Criar(Hoje, (TipoLancamento)99, 10m, null));

        Assert.Equal("O tipo do lançamento deve ser Credito ou Debito.", erro.Message);
    }

    [Fact]
    public void Criar_SemData_Recusa()
    {
        var erro = Assert.Throws<RegraDeNegocioException>(() =>
            Lancamento.Criar(default, TipoLancamento.Credito, 10m, null));

        Assert.Equal("A data do lançamento é obrigatória.", erro.Message);
    }

    [Fact]
    public void Criar_ComDescricaoMaiorQueOLimite_Recusa()
    {
        var descricaoGrande = new string('x', Lancamento.TamanhoMaximoDescricao + 1);

        Assert.Throws<RegraDeNegocioException>(() =>
            Lancamento.Criar(Hoje, TipoLancamento.Credito, 10m, descricaoGrande));
    }
}
