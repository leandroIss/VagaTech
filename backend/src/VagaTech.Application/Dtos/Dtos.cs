using VagaTech.Domain.Enums;

namespace VagaTech.Application.Dtos;

// ---- Auth
public record RegistroRequest(string Nome, string Email, string Senha, bool AceitouTermos);
public record LoginRequest(string Email, string Senha);
public record UsuarioDto(Guid Id, string Nome, string Email, Plano Plano, DateTime? PlanoExpiraEm, PerfilUsuario Perfil);
public record AuthResponse(string Token, DateTime ExpiraEm, UsuarioDto Usuario);

// ---- Espaços
public record EspacoRequest(string Titulo, string Local, string Cidade, string Uf, TipoEspaco Tipo,
    decimal AreaM2, int FluxoDiario, decimal ValorMensal, string? ImagemUrl);

public class EspacoFiltro
{
    public string? Busca { get; set; }
    public string? Cidade { get; set; }
    public string? Uf { get; set; }
    public TipoEspaco? Tipo { get; set; }
    public decimal? ValorMin { get; set; }
    public decimal? ValorMax { get; set; }
    public decimal? AreaMin { get; set; }
    public int? FluxoMin { get; set; }
    public bool ApenasDestaques { get; set; }
    public int Pagina { get; set; } = 1;
    public int Tamanho { get; set; } = 12;
}

public record EspacoResponse(Guid Id, string Titulo, string Local, string Cidade, string Uf, TipoEspaco Tipo,
    decimal AreaM2, int FluxoDiario, decimal ValorMensal, string? ImagemUrl, bool IsDestaque,
    bool SeloVerificado, string Disponibilidade, DateOnly? DisponivelAPartirDe);

public record PeriodoOcupadoDto(DateOnly Inicio, DateOnly Fim);

public record EspacoDetalheResponse(EspacoResponse Espaco, string ProprietarioNome,
    IReadOnlyList<PeriodoOcupadoDto> PeriodosOcupados, int MesesMinimo, int MesesMaximo);

public record MeuEspacoResponse(EspacoResponse Espaco, int ReservasPendentes, DateTime? DestaqueAte);
public record DestaqueRequest(int Dias);
public record DestaqueResponse(DateTime DestaqueAte, OrigemDestaque Origem, decimal ValorCobrado);
public record SugestaoValorResponse(decimal ValorSugerido);

// ---- Reservas
public record ReservaRequest(Guid EspacoId, DateOnly DataInicio, int Meses);
public record MotivoRequest(string? Motivo);

public record ReservaResponse(Guid Id, Guid EspacoId, string EspacoTitulo, DateOnly DataInicio, DateOnly DataFim,
    int Meses, decimal ValorBruto, decimal TaxaPercentual, decimal ValorTaxa, decimal ValorLiquido,
    StatusReserva Status, bool Concluida, string? LocatarioNome, DateTime CriadaEm);

public class ReservaFiltro
{
    public StatusReserva? Status { get; set; }
    public Guid? EspacoId { get; set; }
    public int Pagina { get; set; } = 1;
    public int Tamanho { get; set; } = 12;
}

// ---- Assinaturas e planos
public record UpgradeRequest(Plano Plano, PeriodoCobranca Periodo);

public record AssinaturaResponse(Guid Id, Plano Plano, StatusAssinatura Status, PeriodoCobranca Periodo,
    decimal ValorMensal, decimal ValorCobrado, DateTime InicioEm, DateTime? FimEm);

public record MinhaAssinaturaResponse(Plano Plano, DateTime? PlanoExpiraEm, AssinaturaResponse? Assinatura,
    int EspacosAtivos, int? LimiteEspacos, int DestaquesAtivos, int LimiteDestaques, decimal TaxaPercentual);

public record PlanoInfoDto(Plano Codigo, string Nome, decimal PrecoMensal, decimal PrecoAnualTotal,
    decimal PrecoAnualEquivalenteMensal, int? LimiteEspacos, int LimiteDestaques, decimal TaxaPercentual,
    bool DestaqueIncluso, bool SeloVerificado, bool MaisPopular);

public record PlanosResponse(IReadOnlyList<PlanoInfoDto> Planos, IReadOnlyDictionary<int, decimal> PrecoDestaqueAvulso,
    int MesesMinimo, int MesesMaximo, decimal DescontoAnualPercentual);

// ---- Painel, públicos e contato
public record PlanoResumoDto(Plano Plano, DateTime? ExpiraEm, int EspacosAtivos, int? LimiteEspacos, decimal TaxaPercentual);

public record PainelResumoResponse(PlanoResumoDto Plano, decimal FaturamentoBruto, decimal TaxasDescontadas,
    decimal FaturamentoLiquido, int ReservasAtivas, int ReservasPendentes, int EspacosDestacados, decimal GastoComDestaques);

public record EstatisticasPublicasResponse(int EspacosAtivos, int Cidades, int FluxoTotalDiario, int ReservasConfirmadas);
public record ContatoRequest(string Nome, string Email, string? Perfil, string Mensagem);
