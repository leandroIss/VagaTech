namespace VagaTech.Domain;

/// <summary>Violação de regra de negócio. O código é estável e o front decide o que mostrar a partir dele.</summary>
public class RegraDeNegocioException(string codigo, string mensagem, int statusHttp = 409) : Exception(mensagem)
{
    public string Codigo { get; } = codigo;
    public int StatusHttp { get; } = statusHttp;
}
