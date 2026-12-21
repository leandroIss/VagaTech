using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using VagaTech.Application.Common;
using VagaTech.Application.Dtos;
using VagaTech.Domain.Entities;
using VagaTech.Domain.Enums;

namespace VagaTech.Application.Services;

public class PainelService(IAppDbContext db, IUsuarioAtual atual, IOptions<PlataformaOptions> opt)
{
    private readonly PlataformaOptions _o = opt.Value;

    /// <summary>Métricas reais do proprietário. Faturamento = reservas confirmadas, no período da confirmação.</summary>
    public async Task<PainelResumoResponse> ResumoAsync(DateOnly? de, DateOnly? ate, CancellationToken ct)
    {
        var uid = atual.Id;
        var agora = DateTime.UtcNow;
        var hoje = Relogio.Hoje;
        var usuario = await db.Usuarios.AsNoTracking().FirstAsync(u => u.Id == uid, ct);
        var pro = usuario.ProVigente(agora);

        var deUtc = de is { } d ? DateTime.SpecifyKind(d.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc) : (DateTime?)null;
        var ateUtc = ate is { } a ? DateTime.SpecifyKind(a.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc) : (DateTime?)null;

        var confirmadas = db.Reservas.AsNoTracking()
            .Where(r => r.Espaco.ProprietarioId == uid && r.Status == StatusReserva.Confirmada);
        if (deUtc is { } i) confirmadas = confirmadas.Where(r => r.RespondidaEm >= i);
        if (ateUtc is { } f) confirmadas = confirmadas.Where(r => r.RespondidaEm < f);

        var bruto = await confirmadas.SumAsync(r => (decimal?)r.ValorBruto, ct) ?? 0m;
        var taxas = await confirmadas.SumAsync(r => (decimal?)r.ValorTaxaPlataforma, ct) ?? 0m;
        var liquido = await confirmadas.SumAsync(r => (decimal?)r.ValorLiquidoProprietario, ct) ?? 0m;

        var gastos = db.Destaques.AsNoTracking().Where(x => x.UsuarioId == uid && x.Origem == OrigemDestaque.Avulso);
        if (deUtc is { } i2) gastos = gastos.Where(x => x.InicioEm >= i2);
        if (ateUtc is { } f2) gastos = gastos.Where(x => x.InicioEm < f2);
        var gasto = await gastos.SumAsync(x => (decimal?)x.ValorPago, ct) ?? 0m;

        var ativas = await db.Reservas.CountAsync(r => r.Espaco.ProprietarioId == uid
            && r.Status == StatusReserva.Confirmada && r.DataFim >= hoje, ct);
        var pendentes = await db.Reservas.CountAsync(r => r.Espaco.ProprietarioId == uid && r.Status == StatusReserva.Pendente, ct);
        var espacos = await db.Espacos.CountAsync(e => e.ProprietarioId == uid && e.Ativo, ct);
        var destacados = await db.Espacos.CountAsync(e => e.ProprietarioId == uid && e.Ativo && e.DestaqueAte > agora, ct);

        var plano = new PlanoResumoDto(pro ? Plano.Pro : Plano.Free, pro ? usuario.PlanoExpiraEm : null, espacos,
            pro ? null : _o.LimiteEspacosFree, pro ? _o.TaxaProPercentual : _o.TaxaFreePercentual);
        return new PainelResumoResponse(plano, bruto, taxas, liquido, ativas, pendentes, destacados, gasto);
    }
}

public class PublicoService(IAppDbContext db, IMemoryCache cache)
{
    public Task<EstatisticasPublicasResponse> EstatisticasAsync(CancellationToken ct) =>
        cache.GetOrCreateAsync("estatisticas-publicas", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
            var q = db.Espacos.AsNoTracking().Where(e => e.Ativo && e.Proprietario.Ativo);
            var espacos = await q.CountAsync(ct);
            var cidades = await q.Select(e => e.Cidade.ToLower()).Distinct().CountAsync(ct);
            var fluxo = await q.SumAsync(e => (long?)e.FluxoDiario, ct) ?? 0L;
            var reservas = await db.Reservas.CountAsync(r => r.Status == StatusReserva.Confirmada, ct);
            return new EstatisticasPublicasResponse(espacos, cidades, (int)Math.Min(fluxo, int.MaxValue), reservas);
        })!;

    public async Task RegistrarContatoAsync(ContatoRequest r, CancellationToken ct)
    {
        db.Mensagens.Add(new MensagemContato
        {
            Nome = r.Nome.Trim(),
            Email = r.Email.Trim().ToLowerInvariant(),
            Perfil = string.IsNullOrWhiteSpace(r.Perfil) ? null : r.Perfil.Trim(),
            Mensagem = r.Mensagem.Trim()
        });
        await db.SaveChangesAsync(ct);
    }
}
