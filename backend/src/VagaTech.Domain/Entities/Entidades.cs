using System.ComponentModel.DataAnnotations.Schema;
using VagaTech.Domain.Enums;

namespace VagaTech.Domain.Entities;

public abstract class EntidadeBase
{
    public Guid Id { get; set; } = Guid.NewGuid();   // Guid: não enumerável (ajuda contra IDOR)
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
    public DateTime? AtualizadoEm { get; set; }
}

public class Usuario : EntidadeBase
{
    public string Nome { get; set; } = null!;
    public string Email { get; set; } = null!;          // normalizado em minúsculas, único
    public string SenhaHash { get; set; } = null!;      // BCrypt
    public PerfilUsuario Perfil { get; set; } = PerfilUsuario.Usuario;
    public Plano Plano { get; set; } = Plano.Free;      // plano vigente (atualizado junto com a Assinatura)
    public DateTime? PlanoExpiraEm { get; set; }
    public DateTime AceitouTermosEm { get; set; }       // LGPD
    public bool Ativo { get; set; } = true;             // soft delete

    public ICollection<Espaco> Espacos { get; set; } = new List<Espaco>();
    public ICollection<Reserva> Reservas { get; set; } = new List<Reserva>();
    public ICollection<Assinatura> Assinaturas { get; set; } = new List<Assinatura>();

    /// <summary>Pro só vale enquanto a assinatura não expirou.</summary>
    public bool ProVigente(DateTime agora) =>
        Plano == Plano.Pro && (PlanoExpiraEm == null || PlanoExpiraEm > agora);
}

public class Espaco : EntidadeBase
{
    public Guid ProprietarioId { get; set; }
    public Usuario Proprietario { get; set; } = null!;

    public string Titulo { get; set; } = null!;
    public string Local { get; set; } = null!;
    public string Cidade { get; set; } = null!;
    public string Uf { get; set; } = null!;
    public TipoEspaco Tipo { get; set; }
    public decimal AreaM2 { get; set; }
    public int FluxoDiario { get; set; }
    public decimal ValorMensal { get; set; }
    public string? ImagemUrl { get; set; }

    public DateTime? DestaqueAte { get; set; }
    [NotMapped] public bool IsDestaque => DestaqueAte.HasValue && DestaqueAte > DateTime.UtcNow;

    public bool Ativo { get; set; } = true;             // soft delete

    public ICollection<Reserva> Reservas { get; set; } = new List<Reserva>();
    public ICollection<Destaque> Destaques { get; set; } = new List<Destaque>();
}

public class Reserva : EntidadeBase
{
    public Guid EspacoId { get; set; }
    public Espaco Espaco { get; set; } = null!;
    public Guid LocatarioId { get; set; }
    public Usuario Locatario { get; set; } = null!;

    public DateOnly DataInicio { get; set; }
    public DateOnly DataFim { get; set; }               // inclusive
    public int QuantidadeMeses { get; set; }

    // Snapshot financeiro: não muda se o espaço, o plano ou a taxa mudarem depois
    public decimal ValorMensalContratado { get; set; }
    public decimal ValorBruto { get; set; }
    public decimal TaxaPlataformaPercentual { get; set; }
    public decimal ValorTaxaPlataforma { get; set; }
    public decimal ValorLiquidoProprietario { get; set; }

    public StatusReserva Status { get; set; } = StatusReserva.Pendente;
    public DateTime? RespondidaEm { get; set; }
    public string? MotivoCancelamento { get; set; }
}

public class Assinatura : EntidadeBase
{
    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;
    public Plano Plano { get; set; }
    public StatusAssinatura Status { get; set; }
    public PeriodoCobranca Periodo { get; set; }
    public decimal ValorMensal { get; set; }            // equivalente mensal
    public decimal ValorCobrado { get; set; }           // total cobrado no período
    public DateTime InicioEm { get; set; }
    public DateTime? FimEm { get; set; }
    public string Provedor { get; set; } = "simulado";  // futuro: stripe, mercadopago, asaas
    public string? ReferenciaExterna { get; set; }
}

public class Destaque : EntidadeBase
{
    public Guid EspacoId { get; set; }
    public Espaco Espaco { get; set; } = null!;
    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;
    public DateTime InicioEm { get; set; }
    public DateTime FimEm { get; set; }
    public OrigemDestaque Origem { get; set; }
    public decimal ValorPago { get; set; }
    public string Provedor { get; set; } = "simulado";
    public string? ReferenciaExterna { get; set; }
}

public class MensagemContato : EntidadeBase
{
    public string Nome { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? Perfil { get; set; }
    public string Mensagem { get; set; } = null!;
}
