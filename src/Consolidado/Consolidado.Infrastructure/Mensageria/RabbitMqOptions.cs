namespace Consolidado.Infrastructure.Mensageria;

public class RabbitMqOptions
{
    public string Host { get; set; } = "localhost";
    public int Porta { get; set; } = 5672;
    public string Usuario { get; set; } = "guest";
    public string Senha { get; set; } = "guest";
}
