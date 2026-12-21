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

public class EspacoService(IAppDbContext db, IUsuarioAtual atual, IOptions<PlataformaOptions> opt, IGatewayPagamento gateway)
{
    private readonly PlataformaOptions _o = opt.Value;
    private static readonly DateTime Nunca = new(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    // ------------------------------------------------------------------ leitura pública
    public async Task<Paginado<EspacoResponse>> ListarAsync(EspacoFiltro f, CancellationToken ct)
    {
        var agora = DateTime.UtcNow;
        var hoje = Relogio.Hoje;
        var pagina = Math.Max(1, f.Pagina);
        var tamanho = Math.Clamp(f.Tamanho, 1, 50);

        var q = db.Espacos.AsNoTracking().Where(e => e.Ativo && e.Proprietario.Ativo);

        if (!string.IsNullOrWhiteSpace(f.Busca))
        {
            var b = f.Busca.Trim().ToLower();
            q = q.Where(e => e.Titulo.ToLower().Contains(b) || e.Local.ToLower().Contains(b) || e.Cidade.ToLower().Contains(b));
        }
        if (!string.IsNullOrWhiteSpace(f.Cidade)) { var c = f.Cidade.Trim().ToLower(); q = q.Where(e => e.Cidade.ToLower() == c); }
        if (!string.IsNullOrWhiteSpace(f.Uf)) { var uf = f.Uf.Trim().ToUpper(); q = q.Where(e => e.Uf == uf); }
        if (f.Tipo is { } tipo) q = q.Where(e => e.Tipo == tipo);
        if (f.ValorMin is { } vmin) q = q.Where(e => e.ValorMensal >= vmin);
        if (f.ValorMax is { } vmax) q = q.Where(e => e.ValorMensal <= vmax);
        if (f.AreaMin is { } amin) q = q.Where(e => e.AreaM2 >= amin);
        if (f.FluxoMin is { } fmin) q = q.Where(e => e.FluxoDiario >= fmin);
        if (f.ApenasDestaques) q = q.Where(e => (e.DestaqueAte ?? Nunca) > agora);

        var total = await q.CountAsync(ct);

        // Destacados primeiro; entre os destacados, proprietários Pro vêm antes; depois os mais recentes.
        var linhas = await q
            .OrderByDescending(e => (e.DestaqueAte ?? Nunca) > agora)
            .ThenByDescending(e => (e.DestaqueAte ?? Nunca) > agora && e.Proprietario.Plano == Plano.Pro
                                   && (e.Proprietario.PlanoExpiraEm == null || e.Proprietario.PlanoExpiraEm > agora))
            .ThenByDescending(e => e.CriadoEm)
            .Skip((pagina - 1) * tamanho).Take(tamanho)
            .Select(e => new
            {
                Espaco = e,
                Pro = e.Proprietario.Plano == Plano.Pro
                      && (e.Proprietario.PlanoExpiraEm == null || e.Proprietario.PlanoExpiraEm > agora)
            })
            .ToListAsync(ct);

        var periodos = await CarregarPeriodosAsync(linhas.Select(l => l.Espaco.Id).ToList(), hoje, ct);
        var itens = linhas.Select(l => Mapear(l.Espaco, l.Pro, agora, hoje, periodos)).ToList();
        return new Paginado<EspacoResponse>(itens, pagina, tamanho, total);
    }

    public async Task<EspacoDetalheResponse> ObterAsync(Guid id, CancellationToken ct)
    {
        var agora = DateTime.UtcNow;
        var hoje = Relogio.Hoje;

        var linha = await db.Espacos.AsNoTracking()
            .Where(e => e.Id == id && e.Ativo && e.Proprietario.Ativo)
            .Select(e => new
            {
                Espaco = e,
                Nome = e.Proprietario.Nome,
                Pro = e.Proprietario.Plano == Plano.Pro
                      && (e.Proprietario.PlanoExpiraEm == null || e.Proprietario.PlanoExpiraEm > agora)
            })
            .FirstOrDefaultAsync(ct) ?? throw NaoEncontrado();

        var periodos = await CarregarPeriodosAsync(new List<Guid> { id }, hoje, ct);
        var ocupados = periodos.TryGetValue(id, out var lista) ? lista : new();

        return new EspacoDetalheResponse(
            Mapear(linha.Espaco, linha.Pro, agora, hoje, periodos),
            linha.Nome,
            ocupados.OrderBy(p => p.Inicio).Select(p => new PeriodoOcupadoDto(p.Inicio, p.Fim)).ToList(),
            _o.MesesMinimo, _o.MesesMaximo);
    }

    public SugestaoValorResponse SugerirValor(decimal areaM2, int fluxoDiario)
    {
        if (areaM2 < 1 || areaM2 > 10_000 || fluxoDiario < 0 || fluxoDiario > 1_000_000)
            throw new RegraDeNegocioException("PARAMETRO_INVALIDO", "Informe uma área entre 1 e 10.000 m² e um fluxo válido.", 400);
        return new SugestaoValorResponse(CalculoFinanceiro.SugerirValorMensal(areaM2, fluxoDiario, _o.ValorBasePorM2, _o.ValorPorPessoaDia));
    }

    // ------------------------------------------------------------------ área do proprietário
    public async Task<IReadOnlyList<MeuEspacoResponse>> MeusAsync(CancellationToken ct)
    {
        var uid = atual.Id;
        var agora = DateTime.UtcNow;
        var hoje = Relogio.Hoje;

        var usuario = await db.Usuarios.AsNoTracking().FirstAsync(u => u.Id == uid, ct);
        var pro = usuario.ProVigente(agora);
        var espacos = await db.Espacos.AsNoTracking()
            .Where(e => e.ProprietarioId == uid && e.Ativo).OrderByDescending(e => e.CriadoEm).ToListAsync(ct);
        var periodos = await CarregarPeriodosAsync(espacos.Select(e => e.Id).ToList(), hoje, ct);
        var pendentes = await db.Reservas.AsNoTracking()
            .Where(r => r.Espaco.ProprietarioId == uid && r.Status == StatusReserva.Pendente)
            .GroupBy(r => r.EspacoId).Select(g => new { Id = g.Key, N = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.N, ct);

        return espacos.Select(e => new MeuEspacoResponse(
            Mapear(e, pro, agora, hoje, periodos),
            pendentes.TryGetValue(e.Id, out var n) ? n : 0,
            e.DestaqueAte > agora ? e.DestaqueAte : null)).ToList();
    }

    public async Task<EspacoResponse> CriarAsync(EspacoRequest r, CancellationToken ct)
    {
        var uid = atual.Id;
        var agora = DateTime.UtcNow;

        // Serializable: dois cadastros simultâneos não furam o limite do plano gratuito.
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == uid && u.Ativo, ct)
            ?? throw new RegraDeNegocioException("NAO_AUTENTICADO", "Sessão inválida. Entre novamente.", 401);
        var pro = usuario.ProVigente(agora);

        if (!pro)
        {
            var ativos = await db.Espacos.CountAsync(e => e.ProprietarioId == uid && e.Ativo, ct);
            if (ativos >= _o.LimiteEspacosFree)
                throw new RegraDeNegocioException("LIMITE_PLANO_FREE",
                    $"O plano gratuito permite {_o.LimiteEspacosFree} espaço ativo. Faça upgrade para o Pro e anuncie quantos quiser.", 403);
        }

        var espaco = new Espaco { ProprietarioId = uid };
        Aplicar(espaco, r);
        db.Espacos.Add(espaco);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Mapear(espaco, pro, agora, Relogio.Hoje, new());
    }

    public async Task<EspacoResponse> AtualizarAsync(Guid id, EspacoRequest r, CancellationToken ct)
    {
        var uid = atual.Id;
        var agora = DateTime.UtcNow;
        // Anti-IDOR: a busca já filtra pelo dono. Espaço de outra pessoa = 404.
        var espaco = await db.Espacos.FirstOrDefaultAsync(e => e.Id == id && e.ProprietarioId == uid && e.Ativo, ct)
            ?? throw NaoEncontrado();
        Aplicar(espaco, r);
        await db.SaveChangesAsync(ct);
        var usuario = await db.Usuarios.AsNoTracking().FirstAsync(u => u.Id == uid, ct);
        return Mapear(espaco, usuario.ProVigente(agora), agora, Relogio.Hoje, new());
    }

    public async Task ExcluirAsync(Guid id, CancellationToken ct)
    {
        var uid = atual.Id;
        var admin = atual.EhAdmin;
        var hoje = Relogio.Hoje;
        var espaco = await db.Espacos.FirstOrDefaultAsync(e => e.Id == id && e.Ativo && (admin || e.ProprietarioId == uid), ct)
            ?? throw NaoEncontrado();

        var emAndamento = await db.Reservas.AnyAsync(r => r.EspacoId == id
            && (r.Status == StatusReserva.Pendente || r.Status == StatusReserva.Confirmada) && r.DataFim >= hoje, ct);
        if (emAndamento)
            throw new RegraDeNegocioException("RESERVAS_FUTURAS", "Este espaço tem reservas em andamento. Resolva-as antes de apagar o anúncio.", 409);

        espaco.Ativo = false;          // soft delete: histórico financeiro preservado
        espaco.DestaqueAte = null;
        await db.SaveChangesAsync(ct);
    }

    // ------------------------------------------------------------------ destaque
    public async Task<DestaqueResponse> DestacarAsync(Guid id, int dias, CancellationToken ct)
    {
        var uid = atual.Id;
        var agora = DateTime.UtcNow;

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var espaco = await db.Espacos.FirstOrDefaultAsync(e => e.Id == id && e.ProprietarioId == uid && e.Ativo, ct)
            ?? throw NaoEncontrado();
        var usuario = await db.Usuarios.FirstAsync(u => u.Id == uid, ct);
        var pro = usuario.ProVigente(agora);

        if (espaco.DestaqueAte > agora)
            throw new RegraDeNegocioException("JA_DESTACADO", "Este espaço já está em destaque.", 409);

        var limite = pro ? _o.LimiteDestaquesPro : _o.LimiteDestaquesFree;
        var vigentes = await db.Espacos.CountAsync(e => e.ProprietarioId == uid && e.Ativo && e.DestaqueAte > agora, ct);
        if (vigentes >= limite)
            throw new RegraDeNegocioException("LIMITE_DESTAQUES",
                pro ? $"Você já tem {limite} espaços em destaque ao mesmo tempo."
                    : "No plano gratuito é possível ter 1 espaço em destaque por vez. O plano Pro libera até 3.", 409);

        decimal valor = 0m;
        string provedor = "interno";
        string? referencia = null;
        if (!pro)
        {
            if (!_o.PrecoDestaqueAvulso.TryGetValue(dias, out valor))
                throw new RegraDeNegocioException("DURACAO_INVALIDA", "Duração de destaque indisponível.", 400);
            var cobranca = await gateway.CobrarAsync(uid, valor, $"Destaque de {dias} dias", ct);
            provedor = cobranca.Provedor;
            referencia = cobranca.Referencia;
        }

        var fim = agora.AddDays(dias);
        var origem = pro ? OrigemDestaque.IncluidoNoPro : OrigemDestaque.Avulso;
        db.Destaques.Add(new Destaque
        {
            EspacoId = id, UsuarioId = uid, InicioEm = agora, FimEm = fim, Origem = origem,
            ValorPago = valor, Provedor = provedor, ReferenciaExterna = referencia
        });
        espaco.DestaqueAte = fim;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new DestaqueResponse(fim, origem, valor);
    }

    public async Task RemoverDestaqueAsync(Guid id, CancellationToken ct)
    {
        var uid = atual.Id;
        var agora = DateTime.UtcNow;
        var espaco = await db.Espacos.FirstOrDefaultAsync(e => e.Id == id && e.ProprietarioId == uid && e.Ativo, ct)
            ?? throw NaoEncontrado();
        espaco.DestaqueAte = null;
        var ultimo = await db.Destaques.Where(d => d.EspacoId == id && d.FimEm > agora)
            .OrderByDescending(d => d.InicioEm).FirstOrDefaultAsync(ct);
        if (ultimo is not null) ultimo.FimEm = agora;
        await db.SaveChangesAsync(ct);
    }

    // ------------------------------------------------------------------ internos
    private static void Aplicar(Espaco e, EspacoRequest r)
    {
        e.Titulo = r.Titulo.Trim();
        e.Local = r.Local.Trim();
        e.Cidade = r.Cidade.Trim();
        e.Uf = r.Uf.Trim().ToUpperInvariant();
        e.Tipo = r.Tipo;
        e.AreaM2 = r.AreaM2;
        e.FluxoDiario = r.FluxoDiario;
        e.ValorMensal = r.ValorMensal;
        e.ImagemUrl = string.IsNullOrWhiteSpace(r.ImagemUrl) ? null : r.ImagemUrl.Trim();
    }

    private async Task<Dictionary<Guid, List<(DateOnly Inicio, DateOnly Fim)>>> CarregarPeriodosAsync(
        List<Guid> ids, DateOnly hoje, CancellationToken ct)
    {
        if (ids.Count == 0) return new();
        var dados = await db.Reservas.AsNoTracking()
            .Where(r => ids.Contains(r.EspacoId)
                        && (r.Status == StatusReserva.Pendente || r.Status == StatusReserva.Confirmada)
                        && r.DataFim >= hoje)
            .Select(r => new { r.EspacoId, r.DataInicio, r.DataFim })
            .ToListAsync(ct);
        return dados.GroupBy(d => d.EspacoId)
            .ToDictionary(g => g.Key, g => g.Select(d => (d.DataInicio, d.DataFim)).ToList());
    }

    private EspacoResponse Mapear(Espaco e, bool proprietarioPro, DateTime agora, DateOnly hoje,
        Dictionary<Guid, List<(DateOnly Inicio, DateOnly Fim)>> periodos)
    {
        var lista = periodos.TryGetValue(e.Id, out var p) ? p : new();
        var disp = Disponibilidade.Calcular(lista, hoje, _o.DiasAlertaVagoEmBreve);
        return new EspacoResponse(e.Id, e.Titulo, e.Local, e.Cidade, e.Uf, e.Tipo, e.AreaM2, e.FluxoDiario,
            e.ValorMensal, e.ImagemUrl, e.DestaqueAte > agora, proprietarioPro, disp.Status, disp.DisponivelAPartirDe);
    }

    private static RegraDeNegocioException NaoEncontrado() =>
        new("ESPACO_NAO_ENCONTRADO", "Espaço não encontrado.", 404);
}
