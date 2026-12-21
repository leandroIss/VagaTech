using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using VagaTech.Domain.Entities;

namespace VagaTech.Application.Common;

/// <summary>Valores de negócio configuráveis (appsettings / variáveis de ambiente, seção "Plataforma").</summary>
public class PlataformaOptions
{
    public const string Secao = "Plataforma";

    public decimal TaxaFreePercentual { get; set; } = 10m;
    public decimal TaxaProPercentual { get; set; } = 7m;          // Pro paga 3 pontos a menos
    public int MesesMinimo { get; set; } = 2;
    public int MesesMaximo { get; set; } = 4;
    public int LimiteEspacosFree { get; set; } = 1;
    public int LimiteDestaquesFree { get; set; } = 1;
    public int LimiteDestaquesPro { get; set; } = 3;
    public decimal ValorBasePorM2 { get; set; } = 75m;
    public decimal ValorPorPessoaDia { get; set; } = 0.9m;
    public int DiasAlertaVagoEmBreve { get; set; } = 30;
    public decimal PrecoProMensal { get; set; } = 49.90m;
    public decimal DescontoAnualPercentual { get; set; } = 15m;
    public Dictionary<int, decimal> PrecoDestaqueAvulso { get; set; } = new()
    {
        [7] = 19.90m, [15] = 34.90m, [30] = 59.90m
    };
}

public class JwtOptions
{
    public const string Secao = "Jwt";
    public string Key { get; set; } = "";
    public string Issuer { get; set; } = "vagatech-api";
    public string Audience { get; set; } = "vagatech-app";
    public int ExpiraMinutos { get; set; } = 120;
}

public record Paginado<T>(IReadOnlyList<T> Itens, int Pagina, int Tamanho, int Total);

public static class Relogio
{
    /// <summary>"Hoje" no Brasil (UTC-3, sem horário de verão desde 2019).</summary>
    public static DateOnly Hoje => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-3));
}

public interface IAppDbContext
{
    DbSet<Usuario> Usuarios { get; }
    DbSet<Espaco> Espacos { get; }
    DbSet<Reserva> Reservas { get; }
    DbSet<Assinatura> Assinaturas { get; }
    DbSet<Destaque> Destaques { get; }
    DbSet<MensagemContato> Mensagens { get; }
    DatabaseFacade Database { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface ISenhaHasher
{
    string Hash(string senha);
    bool Verificar(string senha, string hash);
}

public interface ITokenService
{
    (string Token, DateTime ExpiraEm) Gerar(Usuario usuario);
}

/// <summary>Usuário da requisição atual. O Id vem SEMPRE do token, nunca do corpo da requisição.</summary>
public interface IUsuarioAtual
{
    Guid Id { get; }
    bool EhAdmin { get; }
}

public record CobrancaResultado(string Provedor, string Referencia);

public interface IGatewayPagamento
{
    Task<CobrancaResultado> CobrarAsync(Guid usuarioId, decimal valor, string descricao, CancellationToken ct = default);
}
