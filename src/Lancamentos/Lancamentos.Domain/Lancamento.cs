namespace Lancamentos.Domain;

/// <summary>Um crédito ou débito no fluxo de caixa do lojista.</summary>
public class Lancamento
{
    public const int TamanhoMaximoDescricao = 200;

    public Guid Id { get; private set; }
    public DateOnly Data { get; private set; }
    public TipoLancamento Tipo { get; private set; }
    public decimal Valor { get; private set; }
    public string? Descricao { get; private set; }
    public DateTime CriadoEm { get; private set; }

    private Lancamento() { } // usado pelo Entity Framework

    /// <summary>Única forma de criar um lançamento: só nasce se for válido.</summary>
    public static Lancamento Criar(DateOnly data, TipoLancamento tipo, decimal valor, string? descricao)
    {
        if (data == default)
            throw new RegraDeNegocioException("A data do lançamento é obrigatória.");

        if (!Enum.IsDefined(tipo))
            throw new RegraDeNegocioException("O tipo do lançamento deve ser Credito ou Debito.");

        if (valor <= 0)
            throw new RegraDeNegocioException("O valor do lançamento deve ser maior que zero.");

        if (descricao is { Length: > TamanhoMaximoDescricao })
            throw new RegraDeNegocioException($"A descrição deve ter no máximo {TamanhoMaximoDescricao} caracteres.");

        return new Lancamento
        {
            Id = Guid.NewGuid(),
            Data = data,
            Tipo = tipo,
            Valor = valor,
            Descricao = descricao,
            CriadoEm = DateTime.UtcNow
        };
    }
}
