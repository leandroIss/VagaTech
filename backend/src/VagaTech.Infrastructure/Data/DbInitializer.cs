using Microsoft.EntityFrameworkCore;
using VagaTech.Application.Common;
using VagaTech.Application.Regras;
using VagaTech.Domain.Entities;
using VagaTech.Domain.Enums;

namespace VagaTech.Infrastructure.Data;

public static class DbInitializer
{
    /// <summary>
    /// Cria/atualiza o schema e garante a constraint anti-overbooking (idempotente).
    /// Se existirem migrations do EF no projeto, usa Migrate(); senão, EnsureCreated().
    /// </summary>
    public static async Task InicializarAsync(AppDbContext db, ISenhaHasher hasher, bool seed, string senhaDemo, CancellationToken ct = default)
    {
        if (db.Database.GetMigrations().Any()) await db.Database.MigrateAsync(ct);
        else await db.Database.EnsureCreatedAsync(ct);

        await db.Database.ExecuteSqlRawAsync("CREATE EXTENSION IF NOT EXISTS btree_gist;", ct);
        await db.Database.ExecuteSqlRawAsync("""
            DO $$
            BEGIN
              IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'ex_reservas_sem_sobreposicao') THEN
                ALTER TABLE "Reservas" ADD CONSTRAINT ex_reservas_sem_sobreposicao
                  EXCLUDE USING gist ("EspacoId" WITH =, daterange("DataInicio", "DataFim", '[]') WITH &&)
                  WHERE ("Status" IN (0, 1));
              END IF;
            END $$;
            """, ct);

        if (seed && !await db.Usuarios.AnyAsync(ct)) await PopularAsync(db, hasher, senhaDemo, ct);
    }

    /// <summary>Dados de demonstração: o catálogo que antes era mocado no front, agora no banco.</summary>
    private static async Task PopularAsync(AppDbContext db, ISenhaHasher hasher, string senha, CancellationToken ct)
    {
        var agora = DateTime.UtcNow;
        var hoje = Relogio.Hoje;
        var hash = hasher.Hash(senha);

        var pro = new Usuario { Nome = "Proprietário Demo", Email = "proprietario@vagatech.com.br", SenhaHash = hash,
            Plano = Plano.Pro, PlanoExpiraEm = agora.AddMonths(6), AceitouTermosEm = agora };
        var free = new Usuario { Nome = "Empreendedor Demo", Email = "empreendedor@vagatech.com.br", SenhaHash = hash, AceitouTermosEm = agora };
        var admin = new Usuario { Nome = "Administrador", Email = "admin@vagatech.com.br", SenhaHash = hash,
            Perfil = PerfilUsuario.Admin, AceitouTermosEm = agora };
        db.Usuarios.AddRange(pro, free, admin);
        db.Assinaturas.Add(new Assinatura { UsuarioId = pro.Id, Plano = Plano.Pro, Status = StatusAssinatura.Ativa,
            Periodo = PeriodoCobranca.Anual, ValorMensal = 42.42m, ValorCobrado = 509.04m, InicioEm = agora, FimEm = agora.AddMonths(6) });

        Espaco Novo(string titulo, string local, TipoEspaco tipo, string foto, int fluxo, decimal area, decimal valor) => new()
        {
            ProprietarioId = pro.Id, Titulo = titulo, Local = local, Cidade = "Salvador", Uf = "BA", Tipo = tipo,
            ImagemUrl = $"https://images.unsplash.com/{foto}?auto=format&fit=crop&w=800&q=60",
            FluxoDiario = fluxo, AreaM2 = area, ValorMensal = valor
        };

        var e1 = Novo("Corredor B — Torre Corporativa Aliança", "Edifício Aliança, Salvador — BA", TipoEspaco.Corredor, "photo-1497366216548-37526070297c", 1240, 18, 2400);
        var e2 = Novo("Hall de entrada — Faculdade Porto Novo", "Campus Ondina, Salvador — BA", TipoEspaco.Hall, "photo-1541339907198-e08756dedf3f", 3010, 9, 1750);
        var e3 = Novo("Praça de circulação — Shopping Rio Vermelho", "Piso L2, Salvador — BA", TipoEspaco.PracaDeCirculacao, "photo-1519567770579-c2fc5380497e", 6480, 6, 3100);
        var e4 = Novo("Quiosque — Terminal Rodoviário Salvador", "Área de embarque, Salvador — BA", TipoEspaco.Quiosque, "photo-1544620347-c4fd4a3d5957", 8200, 4, 3800);
        var e5 = Novo("Sala comercial 302 — Ed. Empresarial Costa Azul", "Costa Azul, Salvador — BA", TipoEspaco.SalaComercial, "photo-1524758631624-e2822e304c36", 420, 24, 1900);
        var e6 = Novo("Corredor de acesso — Academia FitZone Pituba", "Pituba, Salvador — BA", TipoEspaco.Corredor, "photo-1571902943202-507ec2618e8f", 950, 7, 1400);
        var e7 = Novo("Espaço coworking — Hub Barra", "Barra, Salvador — BA", TipoEspaco.Coworking, "photo-1497215728101-856f4ea42174", 610, 30, 2650);
        e3.ImagemUrl = "images/shopping.jpg";
        db.Espacos.AddRange (e1, e2, e3, e4, e5, e6, e7);

        foreach (var (e, dias, origem) in new[] { (e4, 30, OrigemDestaque.IncluidoNoPro), (e3, 15, OrigemDestaque.IncluidoNoPro), (e1, 7, OrigemDestaque.IncluidoNoPro) })
        {
            e.DestaqueAte = agora.AddDays(dias);
            db.Destaques.Add(new Destaque { EspacoId = e.Id, UsuarioId = pro.Id, InicioEm = agora, FimEm = e.DestaqueAte.Value, Origem = origem });
        }

        // Reservas confirmadas que fazem o status derivado ficar igual ao do protótipo:
        // e2 e e6 "vagam em breve" (fim em 12 dias) e e3 está ocupado por mais de 30 dias.
        void Reservar(Espaco e, int diasParaFim)
        {
            var fim = hoje.AddDays(diasParaFim);
            var inicio = fim.AddDays(1).AddMonths(-3);
            var f = CalculoFinanceiro.Calcular(e.ValorMensal, 3, 7m);
            db.Reservas.Add(new Reserva
            {
                EspacoId = e.Id, LocatarioId = free.Id, DataInicio = inicio, DataFim = fim, QuantidadeMeses = 3,
                ValorMensalContratado = e.ValorMensal, ValorBruto = f.Bruto, TaxaPlataformaPercentual = f.TaxaPercentual,
                ValorTaxaPlataforma = f.Taxa, ValorLiquidoProprietario = f.Liquido,
                Status = StatusReserva.Confirmada, RespondidaEm = agora.AddDays(-20)
            });
        }
        Reservar(e2, 12);
        Reservar(e6, 12);
        Reservar(e3, 45);

        await db.SaveChangesAsync(ct);
    }
}
