using Microsoft.EntityFrameworkCore;
using VagaTech.Application.Common;
using VagaTech.Domain.Entities;

namespace VagaTech.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Espaco> Espacos => Set<Espaco>();
    public DbSet<Reserva> Reservas => Set<Reserva>();
    public DbSet<Assinatura> Assinaturas => Set<Assinatura>();
    public DbSet<Destaque> Destaques => Set<Destaque>();
    public DbSet<MensagemContato> Mensagens => Set<MensagemContato>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Usuario>(e =>
        {
            e.Property(x => x.Nome).HasMaxLength(100).IsRequired();
            e.Property(x => x.Email).HasMaxLength(254).IsRequired();
            e.Property(x => x.SenhaHash).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();
        });

        mb.Entity<Espaco>(e =>
        {
            e.Property(x => x.Titulo).HasMaxLength(120).IsRequired();
            e.Property(x => x.Local).HasMaxLength(200).IsRequired();
            e.Property(x => x.Cidade).HasMaxLength(80).IsRequired();
            e.Property(x => x.Uf).HasMaxLength(2).IsRequired();
            e.Property(x => x.AreaM2).HasPrecision(10, 2);
            e.Property(x => x.ValorMensal).HasPrecision(12, 2);
            e.Property(x => x.ImagemUrl).HasMaxLength(500);
            e.Ignore(x => x.IsDestaque);
            e.HasOne(x => x.Proprietario).WithMany(u => u.Espacos).HasForeignKey(x => x.ProprietarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.Ativo, x.DestaqueAte });
            e.HasIndex(x => x.ProprietarioId);
        });

        mb.Entity<Reserva>(e =>
        {
            e.Property(x => x.ValorMensalContratado).HasPrecision(12, 2);
            e.Property(x => x.ValorBruto).HasPrecision(12, 2);
            e.Property(x => x.TaxaPlataformaPercentual).HasPrecision(5, 2);
            e.Property(x => x.ValorTaxaPlataforma).HasPrecision(12, 2);
            e.Property(x => x.ValorLiquidoProprietario).HasPrecision(12, 2);
            e.Property(x => x.MotivoCancelamento).HasMaxLength(300);
            e.HasOne(x => x.Espaco).WithMany(s => s.Reservas).HasForeignKey(x => x.EspacoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Locatario).WithMany(u => u.Reservas).HasForeignKey(x => x.LocatarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.EspacoId, x.DataInicio, x.DataFim });
            e.HasIndex(x => x.LocatarioId);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("ck_reservas_datas", "\"DataFim\" >= \"DataInicio\"");
                t.HasCheckConstraint("ck_reservas_valores", "\"ValorBruto\" = \"ValorTaxaPlataforma\" + \"ValorLiquidoProprietario\"");
            });
        });

        mb.Entity<Assinatura>(e =>
        {
            e.Property(x => x.ValorMensal).HasPrecision(12, 2);
            e.Property(x => x.ValorCobrado).HasPrecision(12, 2);
            e.Property(x => x.Provedor).HasMaxLength(40).IsRequired();
            e.Property(x => x.ReferenciaExterna).HasMaxLength(120);
            e.HasOne(x => x.Usuario).WithMany(u => u.Assinaturas).HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.UsuarioId, x.Status });
        });

        mb.Entity<Destaque>(e =>
        {
            e.Property(x => x.ValorPago).HasPrecision(12, 2);
            e.Property(x => x.Provedor).HasMaxLength(40).IsRequired();
            e.Property(x => x.ReferenciaExterna).HasMaxLength(120);
            e.HasOne(x => x.Espaco).WithMany(s => s.Destaques).HasForeignKey(x => x.EspacoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.UsuarioId);
        });

        mb.Entity<MensagemContato>(e =>
        {
            e.Property(x => x.Nome).HasMaxLength(100).IsRequired();
            e.Property(x => x.Email).HasMaxLength(254).IsRequired();
            e.Property(x => x.Perfil).HasMaxLength(30);
            e.Property(x => x.Mensagem).HasMaxLength(2000).IsRequired();
        });
    }

    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        var agora = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<EntidadeBase>().Where(e => e.State == EntityState.Modified))
            entry.Entity.AtualizadoEm = agora;
        return base.SaveChangesAsync(ct);
    }
}
