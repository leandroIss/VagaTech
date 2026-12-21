namespace VagaTech.Application.Regras;

public record ResultadoFinanceiro(decimal Bruto, decimal TaxaPercentual, decimal Taxa, decimal Liquido);

public static class CalculoFinanceiro
{
    public static ResultadoFinanceiro Calcular(decimal valorMensal, int meses, decimal taxaPercentual)
    {
        var bruto = Math.Round(valorMensal * meses, 2, MidpointRounding.AwayFromZero);
        var taxa = Math.Round(bruto * taxaPercentual / 100m, 2, MidpointRounding.AwayFromZero);
        return new ResultadoFinanceiro(bruto, taxaPercentual, taxa, bruto - taxa);
    }

    /// <summary>Fórmula que antes vivia no front: o fluxo de pessoas pesa tanto quanto (ou mais que) a área.</summary>
    public static decimal SugerirValorMensal(decimal areaM2, decimal fluxoDiario, decimal basePorM2, decimal porPessoaDia)
    {
        var bruto = areaM2 * basePorM2 + fluxoDiario * porPessoaDia;
        return Math.Round(bruto / 10m, 0, MidpointRounding.AwayFromZero) * 10m;
    }
}

public record StatusDisponibilidade(string Status, DateOnly? DisponivelAPartirDe);

public static class Disponibilidade
{
    public const string Disponivel = "disponivel";
    public const string PoucosDias = "poucos-dias";
    public const string Ocupado = "ocupado";

    /// <summary>
    /// Deriva o status a partir das reservas ativas (Pendente/Confirmada). Reservas em sequência
    /// (uma começa no dia seguinte ao fim da outra) contam como uma só ocupação contínua.
    /// </summary>
    public static StatusDisponibilidade Calcular(
        IEnumerable<(DateOnly Inicio, DateOnly Fim)> periodos, DateOnly hoje, int diasAlerta)
    {
        var lista = periodos.ToList();
        var atual = lista.Where(p => p.Inicio <= hoje && p.Fim >= hoje).OrderByDescending(p => p.Fim).FirstOrDefault();
        if (atual == default) return new StatusDisponibilidade(Disponivel, null);

        var fim = atual.Fim;
        bool estendeu;
        do
        {
            estendeu = false;
            foreach (var p in lista)
            {
                if (p.Inicio <= fim.AddDays(1) && p.Fim > fim) { fim = p.Fim; estendeu = true; }
            }
        } while (estendeu);

        var diasRestantes = fim.DayNumber - hoje.DayNumber + 1;
        return new StatusDisponibilidade(diasRestantes <= diasAlerta ? PoucosDias : Ocupado, fim.AddDays(1));
    }
}
