namespace Consolidado.Domain;

/// <summary>Erro lançado quando uma regra de negócio é violada.</summary>
public class RegraDeNegocioException(string mensagem) : Exception(mensagem);
