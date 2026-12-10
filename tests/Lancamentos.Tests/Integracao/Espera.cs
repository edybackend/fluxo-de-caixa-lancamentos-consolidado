namespace Lancamentos.Tests.Integracao;

public static class Espera
{
    /// <summary>Espera até a condição ser verdadeira, por no máximo 10 segundos.</summary>
    public static async Task<bool> AteAsync(Func<Task<bool>> condicao)
    {
        var limite = DateTime.UtcNow.AddSeconds(10);

        while (DateTime.UtcNow < limite)
        {
            if (await condicao())
                return true;

            await Task.Delay(100);
        }

        return false;
    }
}
