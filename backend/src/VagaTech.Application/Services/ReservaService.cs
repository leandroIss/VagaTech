using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VagaTech.Application.Common;
using VagaTech.Application.Dtos;
using VagaTech.Application.Regras;
using VagaTech.Domain;
using VagaTech.Domain.Entities;
using VagaTech.Domain.Enums;

namespace VagaTech.Application.Services;

public class ReservaService(IAppDbContext db, IUsuarioAtual atual, IOptions<PlataformaOptions> opt)
{
    private readonly PlataformaOptions _o = opt.Value;

    public async Task<ReservaResponse> CriarAsync(ReservaRequest r, CancellationToken ct)
    {
        var uid = atual.Id;
        var agora = DateTime.UtcNow;
        var hoje = Relogio.Hoje;

        if (r.Meses < _o.MesesMinimo || r.Meses > _o.MesesMaximo)
            throw new RegraDeNegocioException("PERIODO_INVALIDO", $"A reserva deve ter entre {_o.MesesMinimo} e {_o.MesesMaximo} meses.", 400);
        if (r.DataInicio < hoje)
            throw new RegraDeNegocioException("PERIODO_INVALIDO", "A data de início não pode estar no passado.", 400);

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var espaco = await db.Espacos.Include(e => e.Proprietario)
            .FirstOrDefaultAsync(e => e.Id == r.EspacoId && e.Ativo && e.Proprietario.Ativo, ct)
            ?? throw new RegraDeNegocioException("ESPACO_NAO_ENCONTRADO", "Espaço não encontrado.", 404);

        if (espaco.ProprietarioId == uid)
            throw new RegraDeNegocioException("PROPRIO_ESPACO", "Você não pode reservar o seu próprio espaço.", 403);

        var fim = r.DataInicio.AddMonths(r.Meses).AddDays(-1);

        // Defesa em duas camadas contra overbooking: esta checagem e a constraint EXCLUDE do banco.
        var conflito = await db.Reservas.AnyAsync(x => x.EspacoId == espaco.Id
            && (x.Status == StatusReserva.Pendente || x.Status == StatusReserva.Confirmada)
            && x.DataInicio <= fim && x.DataFim >= r.DataInicio, ct);
        if (conflito)
            throw new RegraDeNegocioException("PERIODO_INDISPONIVEL", "O espaço já está reservado em parte desse período.", 409);

        var taxa = espaco.Proprietario.ProVigente(agora) ? _o.TaxaProPercentual : _o.TaxaFreePercentual;
        var f = CalculoFinanceiro.Calcular(espaco.ValorMensal, r.Meses, taxa);

        var reserva = new Reserva
        {
            EspacoId = espaco.Id,
            LocatarioId = uid,
            DataInicio = r.DataInicio,
            DataFim = fim,
            QuantidadeMeses = r.Meses,
            ValorMensalContratado = espaco.ValorMensal,
            ValorBruto = f.Bruto,
            TaxaPlataformaPercentual = f.TaxaPercentual,
            ValorTaxaPlataforma = f.Taxa,
            ValorLiquidoProprietario = f.Liquido,
            Status = StatusReserva.Pendente
        };
        db.Reservas.Add(reserva);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Mapear(reserva, espaco.Titulo, null, hoje);
    }

    public Task<Paginado<ReservaResponse>> MinhasAsync(ReservaFiltro f, CancellationToken ct)
    {
        var uid = atual.Id;
        return ListarAsync(db.Reservas.AsNoTracking().Where(r => r.LocatarioId == uid), f, false, ct);
    }

    public Task<Paginado<ReservaResponse>> RecebidasAsync(ReservaFiltro f, CancellationToken ct)
    {
        var uid = atual.Id;
        return ListarAsync(db.Reservas.AsNoTracking().Where(r => r.Espaco.ProprietarioId == uid), f, true, ct);
    }

    public async Task<ReservaResponse> ObterAsync(Guid id, CancellationToken ct)
    {
        var uid = atual.Id;
        var hoje = Relogio.Hoje;
        var linha = await db.Reservas.AsNoTracking()
            .Where(r => r.Id == id && (r.LocatarioId == uid || r.Espaco.ProprietarioId == uid))
            .Select(r => new { r, Titulo = r.Espaco.Titulo, Locatario = r.Locatario.Nome, EhDono = r.Espaco.ProprietarioId == uid })
            .FirstOrDefaultAsync(ct) ?? throw ReservaNaoEncontrada();
        return Mapear(linha.r, linha.Titulo, linha.EhDono ? linha.Locatario : null, hoje);
    }

    public Task<ReservaResponse> ConfirmarAsync(Guid id, CancellationToken ct) =>
        ResponderAsync(id, StatusReserva.Confirmada, null, ct);

    public Task<ReservaResponse> RecusarAsync(Guid id, string? motivo, CancellationToken ct) =>
        ResponderAsync(id, StatusReserva.Recusada, motivo, ct);

    public async Task<ReservaResponse> CancelarAsync(Guid id, string? motivo, CancellationToken ct)
    {
        var uid = atual.Id;
        var hoje = Relogio.Hoje;
        var r = await db.Reservas.Include(x => x.Espaco)
            .FirstOrDefaultAsync(x => x.Id == id && x.LocatarioId == uid, ct) ?? throw ReservaNaoEncontrada();

        var pode = r.Status == StatusReserva.Pendente || (r.Status == StatusReserva.Confirmada && r.DataInicio > hoje);
        if (!pode)
            throw new RegraDeNegocioException("STATUS_INVALIDO", "Essa reserva não pode mais ser cancelada.", 409);

        r.Status = StatusReserva.Cancelada;
        r.RespondidaEm = DateTime.UtcNow;
        r.MotivoCancelamento = motivo?.Trim();
        await db.SaveChangesAsync(ct);
        return Mapear(r, r.Espaco.Titulo, null, hoje);
    }

    // ------------------------------------------------------------------ internos
    private async Task<ReservaResponse> ResponderAsync(Guid id, StatusReserva novo, string? motivo, CancellationToken ct)
    {
        var uid = atual.Id;
        var r = await db.Reservas.Include(x => x.Espaco).Include(x => x.Locatario)
            .FirstOrDefaultAsync(x => x.Id == id && x.Espaco.ProprietarioId == uid, ct) ?? throw ReservaNaoEncontrada();

        if (r.Status != StatusReserva.Pendente)
            throw new RegraDeNegocioException("STATUS_INVALIDO", "Só reservas pendentes podem ser confirmadas ou recusadas.", 409);

        r.Status = novo;
        r.RespondidaEm = DateTime.UtcNow;
        if (novo == StatusReserva.Recusada) r.MotivoCancelamento = motivo?.Trim();
        await db.SaveChangesAsync(ct);
        return Mapear(r, r.Espaco.Titulo, r.Locatario.Nome, Relogio.Hoje);
    }

    private static async Task<Paginado<ReservaResponse>> ListarAsync(
        IQueryable<Reserva> q, ReservaFiltro f, bool mostrarLocatario, CancellationToken ct)
    {
        var hoje = Relogio.Hoje;
        var pagina = Math.Max(1, f.Pagina);
        var tamanho = Math.Clamp(f.Tamanho, 1, 50);
        if (f.Status is { } status) q = q.Where(r => r.Status == status);
        if (f.EspacoId is { } espacoId) q = q.Where(r => r.EspacoId == espacoId);

        var total = await q.CountAsync(ct);
        var linhas = await q.OrderByDescending(r => r.CriadoEm)
            .Skip((pagina - 1) * tamanho).Take(tamanho)
            .Select(r => new { r, Titulo = r.Espaco.Titulo, Locatario = r.Locatario.Nome })
            .ToListAsync(ct);

        var itens = linhas.Select(l => Mapear(l.r, l.Titulo, mostrarLocatario ? l.Locatario : null, hoje)).ToList();
        return new Paginado<ReservaResponse>(itens, pagina, tamanho, total);
    }

    private static ReservaResponse Mapear(Reserva r, string titulo, string? locatarioNome, DateOnly hoje) =>
        new(r.Id, r.EspacoId, titulo, r.DataInicio, r.DataFim, r.QuantidadeMeses, r.ValorBruto,
            r.TaxaPlataformaPercentual, r.ValorTaxaPlataforma, r.ValorLiquidoProprietario, r.Status,
            r.Status == StatusReserva.Confirmada && r.DataFim < hoje, locatarioNome, r.CriadoEm);

    private static RegraDeNegocioException ReservaNaoEncontrada() =>
        new("RESERVA_NAO_ENCONTRADA", "Reserva não encontrada.", 404);
}
