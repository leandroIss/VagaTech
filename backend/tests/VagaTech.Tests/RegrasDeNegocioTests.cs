using VagaTech.Application.Regras;
using Xunit;

namespace VagaTech.Tests;

public class CalculoFinanceiroTests
{
    [Fact]
    public void Free_paga_10_por_cento_de_taxa()
    {
        var r = CalculoFinanceiro.Calcular(valorMensal: 2400m, meses: 3, taxaPercentual: 10m);
        Assert.Equal(7200m, r.Bruto);
        Assert.Equal(720m, r.Taxa);
        Assert.Equal(6480m, r.Liquido);
    }

    [Fact]
    public void Pro_paga_7_por_cento_de_taxa()
    {
        var r = CalculoFinanceiro.Calcular(2400m, 3, 7m);
        Assert.Equal(504m, r.Taxa);
        Assert.Equal(6696m, r.Liquido);
    }

    [Fact]
    public void Bruto_e_sempre_taxa_mais_liquido_mesmo_com_arredondamento()
    {
        var r = CalculoFinanceiro.Calcular(1999.99m, 3, 7m);
        Assert.Equal(r.Bruto, r.Taxa + r.Liquido);
        Assert.Equal(Math.Round(r.Taxa, 2), r.Taxa);
    }

    [Theory]
    [InlineData(18, 1240, 2470)]   // 18*75 + 1240*0,9 = 2466 -> 2470
    [InlineData(4, 8200, 7680)]    // 300 + 7380 = 7680
    public void Valor_sugerido_segue_a_formula_do_prototipo(decimal area, decimal fluxo, decimal esperado) =>
        Assert.Equal(esperado, CalculoFinanceiro.SugerirValorMensal(area, fluxo, 75m, 0.9m));
}

public class DisponibilidadeTests
{
    private static readonly DateOnly Hoje = new(2026, 12, 14);

    [Fact]
    public void Sem_reservas_o_espaco_esta_disponivel()
    {
        var r = Disponibilidade.Calcular(Array.Empty<(DateOnly, DateOnly)>(), Hoje, 30);
        Assert.Equal(Disponibilidade.Disponivel, r.Status);
        Assert.Null(r.DisponivelAPartirDe);
    }

    [Fact]
    public void Reserva_que_termina_em_ate_30_dias_marca_vagando_em_breve()
    {
        var r = Disponibilidade.Calcular(new[] { (Hoje.AddMonths(-2), Hoje.AddDays(12)) }, Hoje, 30);
        Assert.Equal(Disponibilidade.PoucosDias, r.Status);
        Assert.Equal(Hoje.AddDays(13), r.DisponivelAPartirDe);
    }

    [Fact]
    public void Reserva_longa_marca_ocupado()
    {
        var r = Disponibilidade.Calcular(new[] { (Hoje.AddMonths(-1), Hoje.AddDays(60)) }, Hoje, 30);
        Assert.Equal(Disponibilidade.Ocupado, r.Status);
    }

    [Fact]
    public void Reservas_em_sequencia_contam_como_uma_ocupacao_continua()
    {
        var periodos = new[]
        {
            (Hoje.AddDays(-10), Hoje.AddDays(5)),
            (Hoje.AddDays(6), Hoje.AddDays(100))
        };
        var r = Disponibilidade.Calcular(periodos, Hoje, 30);
        Assert.Equal(Disponibilidade.Ocupado, r.Status);
        Assert.Equal(Hoje.AddDays(101), r.DisponivelAPartirDe);
    }

    [Fact]
    public void Reserva_futura_nao_ocupa_o_espaco_hoje()
    {
        var r = Disponibilidade.Calcular(new[] { (Hoje.AddDays(10), Hoje.AddDays(100)) }, Hoje, 30);
        Assert.Equal(Disponibilidade.Disponivel, r.Status);
    }
}
