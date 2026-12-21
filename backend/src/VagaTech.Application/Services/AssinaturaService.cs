using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VagaTech.Application.Common;
using VagaTech.Application.Dtos;
using VagaTech.Domain;
using VagaTech.Domain.Entities;
using VagaTech.Domain.Enums;

namespace VagaTech.Application.Services;

public class AssinaturaService(IAppDbContext db, IUsuarioAtual atual, IOptions<PlataformaOptions> opt, IGatewayPagamento gateway)
{
    private readonly PlataformaOptions _o = opt.Value;

    public PlanosResponse Planos()
    {
        var anualTotal = TotalAnual();
        var planos = new List<PlanoInfoDto>
        {
            new(Plano.Free, "Gratuito", 0m, 0m, 0m, _o.LimiteEspacosFree, _o.LimiteDestaquesFree,
                _o.TaxaFreePercentual, false, false, false),
            new(Plano.Pro, "Pro", _o.PrecoProMensal, anualTotal, Math.Round(anualTotal / 12m, 2), null,
                _o.LimiteDestaquesPro, _o.TaxaProPercentual, true, true, true)
        };
        return new PlanosResponse(planos, _o.PrecoDestaqueAvulso, _o.MesesMinimo, _o.MesesMaximo, _o.DescontoAnualPercentual);
    }

    public async Task<MinhaAssinaturaResponse> MinhaAsync(CancellationToken ct)
    {
        var uid = atual.Id;
        var agora = DateTime.UtcNow;
        var usuario = await db.Usuarios.AsNoTracking().FirstAsync(u => u.Id == uid, ct);
        var pro = usuario.ProVigente(agora);

        var assinatura = await db.Assinaturas.AsNoTracking()
            .Where(a => a.UsuarioId == uid && (a.Status == StatusAssinatura.Ativa || a.Status == StatusAssinatura.Cancelada) && a.FimEm > agora)
            .OrderByDescending(a => a.InicioEm).FirstOrDefaultAsync(ct);

        var espacos = await db.Espacos.CountAsync(e => e.ProprietarioId == uid && e.Ativo, ct);
        var destaques = await db.Espacos.CountAsync(e => e.ProprietarioId == uid && e.Ativo && e.DestaqueAte > agora, ct);

        return new MinhaAssinaturaResponse(
            pro ? Plano.Pro : Plano.Free, pro ? usuario.PlanoExpiraEm : null,
            assinatura is null ? null : Mapear(assinatura),
            espacos, pro ? null : _o.LimiteEspacosFree,
            destaques, pro ? _o.LimiteDestaquesPro : _o.LimiteDestaquesFree,
            pro ? _o.TaxaProPercentual : _o.TaxaFreePercentual);
    }

    /// <summary>Upgrade simulado. Em produção o gateway confirma o pagamento via webhook antes de ativar o plano.</summary>
    public async Task<AssinaturaResponse> UpgradeAsync(UpgradeRequest r, CancellationToken ct)
    {
        var uid = atual.Id;
        var agora = DateTime.UtcNow;

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var usuario = await db.Usuarios.FirstAsync(u => u.Id == uid && u.Ativo, ct);
        if (usuario.ProVigente(agora))
            throw new RegraDeNegocioException("JA_E_PRO", "Você já é assinante do plano Pro.", 409);

        var anual = r.Periodo == PeriodoCobranca.Anual;
        var total = anual ? TotalAnual() : _o.PrecoProMensal;
        var meses = anual ? 12 : 1;
        var cobranca = await gateway.CobrarAsync(uid, total, $"Plano Pro ({r.Periodo})", ct);

        var assinatura = new Assinatura
        {
            UsuarioId = uid, Plano = Plano.Pro, Status = StatusAssinatura.Ativa, Periodo = r.Periodo,
            ValorMensal = Math.Round(total / meses, 2), ValorCobrado = total,
            InicioEm = agora, FimEm = agora.AddMonths(meses),
            Provedor = cobranca.Provedor, ReferenciaExterna = cobranca.Referencia
        };
        db.Assinaturas.Add(assinatura);
        usuario.Plano = Plano.Pro;
        usuario.PlanoExpiraEm = assinatura.FimEm;

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Mapear(assinatura);
    }

    /// <summary>Cancela a renovação. O plano Pro continua valendo até o fim do período já pago.</summary>
    public async Task<AssinaturaResponse> CancelarAsync(CancellationToken ct)
    {
        var uid = atual.Id;
        var assinatura = await db.Assinaturas
            .Where(a => a.UsuarioId == uid && a.Status == StatusAssinatura.Ativa)
            .OrderByDescending(a => a.InicioEm).FirstOrDefaultAsync(ct)
            ?? throw new RegraDeNegocioException("SEM_ASSINATURA_ATIVA", "Você não tem uma assinatura ativa para cancelar.", 409);
        assinatura.Status = StatusAssinatura.Cancelada;
        await db.SaveChangesAsync(ct);
        return Mapear(assinatura);
    }

    private decimal TotalAnual() =>
        Math.Round(_o.PrecoProMensal * 12m * (1m - _o.DescontoAnualPercentual / 100m), 2);

    private static AssinaturaResponse Mapear(Assinatura a) =>
        new(a.Id, a.Plano, a.Status, a.Periodo, a.ValorMensal, a.ValorCobrado, a.InicioEm, a.FimEm);
}
