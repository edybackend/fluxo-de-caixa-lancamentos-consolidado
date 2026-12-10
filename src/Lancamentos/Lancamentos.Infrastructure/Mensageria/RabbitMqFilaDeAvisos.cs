using System.Text;
using FluxoCaixa.Contratos;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Lancamentos.Infrastructure.Mensageria;

/// <summary>Envia os avisos para o RabbitMQ, esperando a confirmação de recebimento.</summary>
public sealed class RabbitMqFilaDeAvisos(IOptions<RabbitMqOptions> options) : IFilaDeAvisos, IAsyncDisposable
{
    private readonly RabbitMqOptions _options = options.Value;
    private IConnection? _conexao;
    private IChannel? _canal;

    public async Task EnviarAsync(string conteudo, CancellationToken cancellationToken)
    {
        var canal = await ObterCanalAsync(cancellationToken);

        var propriedades = new BasicProperties { Persistent = true };

        await canal.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: Filas.LancamentosRegistrados,
            mandatory: true,
            basicProperties: propriedades,
            body: Encoding.UTF8.GetBytes(conteudo),
            cancellationToken: cancellationToken);
    }

    private async Task<IChannel> ObterCanalAsync(CancellationToken cancellationToken)
    {
        if (_canal is { IsOpen: true })
            return _canal;

        await DisposeAsync();

        var fabrica = new ConnectionFactory
        {
            HostName = _options.Host,
            Port = _options.Porta,
            UserName = _options.Usuario,
            Password = _options.Senha
        };

        _conexao = await fabrica.CreateConnectionAsync(cancellationToken);

        // Com a confirmação ligada, o envio só termina quando o RabbitMQ confirma que guardou a mensagem.
        var opcoesDoCanal = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);

        _canal = await _conexao.CreateChannelAsync(opcoesDoCanal, cancellationToken);

        await DeclararFilasAsync(_canal, cancellationToken);

        return _canal;
    }

    private static async Task DeclararFilasAsync(IChannel canal, CancellationToken cancellationToken)
    {
        await canal.QueueDeclareAsync(
            queue: Filas.LancamentosRegistradosErros,
            durable: true, exclusive: false, autoDelete: false,
            cancellationToken: cancellationToken);

        // Mensagem rejeitada pelo Consolidado vai para a fila de erros.
        var argumentos = new Dictionary<string, object?>
        {
            ["x-dead-letter-exchange"] = string.Empty,
            ["x-dead-letter-routing-key"] = Filas.LancamentosRegistradosErros
        };

        await canal.QueueDeclareAsync(
            queue: Filas.LancamentosRegistrados,
            durable: true, exclusive: false, autoDelete: false,
            arguments: argumentos,
            cancellationToken: cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (_canal is not null) await _canal.DisposeAsync();
        if (_conexao is not null) await _conexao.DisposeAsync();
        _canal = null;
        _conexao = null;
    }
}
