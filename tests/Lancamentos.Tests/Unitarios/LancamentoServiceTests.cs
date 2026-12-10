using FluxoCaixa.Contratos;
using Lancamentos.Application;
using Lancamentos.Domain;

namespace Lancamentos.Tests.Unitarios;

public class LancamentoServiceTests
{
    private static readonly DateOnly Hoje = new(2026, 12, 10);

    private readonly RepositorioEmMemoria _repositorio = new();
    private readonly LancamentoService _servico;

    public LancamentoServiceTests()
    {
        _servico = new LancamentoService(_repositorio);
    }

    [Fact]
    public async Task Registrar_ComDadosValidos_GravaOLancamentoEOAviso()
    {
        var request = new RegistrarLancamentoRequest(Hoje, TipoLancamento.Debito, 80m, "Compra de mercadoria");

        var resposta = await _servico.RegistrarAsync(request, CancellationToken.None);

        var lancamento = Assert.Single(_repositorio.Lancamentos);
        Assert.Equal(resposta.Id, lancamento.Id);

        var aviso = Assert.Single(_repositorio.Avisos);
        Assert.Equal(new LancamentoRegistrado(lancamento.Id, Hoje, "Debito", 80m), aviso);
    }

    [Fact]
    public async Task Registrar_ComValorInvalido_NaoGravaNada()
    {
        var request = new RegistrarLancamentoRequest(Hoje, TipoLancamento.Credito, 0m, null);

        await Assert.ThrowsAsync<RegraDeNegocioException>(() =>
            _servico.RegistrarAsync(request, CancellationToken.None));

        Assert.Empty(_repositorio.Lancamentos);
        Assert.Empty(_repositorio.Avisos);
    }

    [Fact]
    public async Task ObterPorId_QuandoNaoExiste_DevolveNulo()
    {
        var resposta = await _servico.ObterPorIdAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(resposta);
    }

    [Fact]
    public async Task ListarPorData_DevolveSoOsLancamentosDoDia()
    {
        var ontem = Hoje.AddDays(-1);
        await _servico.RegistrarAsync(new RegistrarLancamentoRequest(Hoje, TipoLancamento.Credito, 10m, null), CancellationToken.None);
        await _servico.RegistrarAsync(new RegistrarLancamentoRequest(Hoje, TipoLancamento.Debito, 5m, null), CancellationToken.None);
        await _servico.RegistrarAsync(new RegistrarLancamentoRequest(ontem, TipoLancamento.Credito, 99m, null), CancellationToken.None);

        var deHoje = await _servico.ListarPorDataAsync(Hoje, CancellationToken.None);

        Assert.Equal(2, deHoje.Count);
        Assert.All(deHoje, lancamento => Assert.Equal(Hoje, lancamento.Data));
    }

    private class RepositorioEmMemoria : ILancamentoRepository
    {
        public List<Lancamento> Lancamentos { get; } = [];
        public List<LancamentoRegistrado> Avisos { get; } = [];

        public Task AdicionarAsync(Lancamento lancamento, LancamentoRegistrado aviso, CancellationToken cancellationToken)
        {
            Lancamentos.Add(lancamento);
            Avisos.Add(aviso);
            return Task.CompletedTask;
        }

        public Task<Lancamento?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Lancamentos.FirstOrDefault(l => l.Id == id));

        public Task<IReadOnlyList<Lancamento>> ListarPorDataAsync(DateOnly data, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Lancamento>>(Lancamentos.Where(l => l.Data == data).ToList());
    }
}
