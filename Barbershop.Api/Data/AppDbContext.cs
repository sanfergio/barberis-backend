using Barbershop.Api.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace Barbershop.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Barbearia> Barbearias => Set<Barbearia>();
    public DbSet<Profissional> Profissionais => Set<Profissional>();
    public DbSet<Servico> Servicos => Set<Servico>();
    public DbSet<Agendamento> Agendamentos => Set<Agendamento>();
    public DbSet<NotificacaoAgendamento> NotificacoesAgendamento => Set<NotificacaoAgendamento>();
    public DbSet<BloqueioHorario> BloqueiosHorario => Set<BloqueioHorario>();
    public DbSet<Barbeiro> Barbeiros => Set<Barbeiro>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<CodigoAutenticacao> CodigosAutenticacao => Set<CodigoAutenticacao>();
    public DbSet<ImagemBarbearia> ImagensBarbearia => Set<ImagemBarbearia>();
    public DbSet<PacoteItem> PacoteItens => Set<PacoteItem>();
    public DbSet<AgendamentoItem> AgendamentoItens => Set<AgendamentoItem>();
    public DbSet<Avaliacao> Avaliacoes => Set<Avaliacao>();

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ChangeTracker.DetectChanges();
        var alterados = ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(e => e.Entity)
            .Where(e => e is Barbearia or Profissional or Servico or ImagemBarbearia)
            .ToList();
        if (alterados.Count == 0)
            return await base.SaveChangesAsync(cancellationToken);

        var transacao = Database.CurrentTransaction is null
            ? await Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;
        try
        {
            var resultado = await base.SaveChangesAsync(cancellationToken);
            var ids = alterados.Select(e => e switch
            {
                Barbearia b => b.Id,
                Profissional p => p.BarbeariaId,
                Servico s => s.BarbeariaId,
                ImagemBarbearia i => i.BarbeariaId,
                _ => 0
            }).Where(id => id > 0).Distinct();

            foreach (var id in ids)
            {
                var barbearia = await Barbearias.FindAsync([id], cancellationToken);
                if (barbearia is null)
                    continue;
                await Entry(barbearia).ReloadAsync(cancellationToken);
                barbearia.AdsStatus = barbearia.EnderecoValidado
                    && !string.IsNullOrWhiteSpace(barbearia.Endereco)
                    && await Profissionais.AnyAsync(p => p.BarbeariaId == id && p.Ativo, cancellationToken)
                    && await Servicos.AnyAsync(s => s.BarbeariaId == id && s.Ativo, cancellationToken)
                    && await ImagensBarbearia.AnyAsync(i => i.BarbeariaId == id, cancellationToken);
            }
            await base.SaveChangesAsync(cancellationToken);
            if (transacao is not null)
                await transacao.CommitAsync(cancellationToken);
            return resultado;
        }
        finally
        {
            if (transacao is not null)
                await transacao.DisposeAsync();
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Avaliacao>(entity =>
        {
            entity.ToTable("Avaliacoes", tabela =>
            {
                tabela.HasCheckConstraint("CK_Avaliacoes_Nota", "\"Nota\" BETWEEN 1 AND 5");
                tabela.HasCheckConstraint("CK_Avaliacoes_Comentario", "length(trim(\"Comentario\")) BETWEEN 1 AND 500");
            });
            entity.Property(a => a.Comentario).HasMaxLength(500).IsRequired();
            entity.HasOne(a => a.Barbearia).WithMany().HasForeignKey(a => a.BarbeariaId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(a => a.Cliente).WithMany().HasForeignKey(a => a.ClienteId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(a => a.Profissional).WithMany()
                .HasForeignKey(a => new { a.BarbeariaId, a.ProfissionalId })
                .HasPrincipalKey(p => new { p.BarbeariaId, p.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(a => new { a.BarbeariaId, a.Id });
        });

        modelBuilder.Entity<PacoteItem>()
            .HasIndex(i => new { i.PacoteId, i.ServicoId })
            .IsUnique();

        modelBuilder.Entity<PacoteItem>()
            .HasOne(i => i.Pacote)
            .WithMany(s => s.ItensDoPacote)
            .HasForeignKey(i => i.PacoteId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<PacoteItem>()
            .HasOne(i => i.Servico)
            .WithMany()
            .HasForeignKey(i => i.ServicoId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<AgendamentoItem>()
            .HasOne(i => i.Servico)
            .WithMany()
            .HasForeignKey(i => i.ServicoId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Agendamento>()
            .HasIndex(a => new { a.ProfissionalId, a.DataHoraInicio })
            .IsUnique()
            .HasFilter($"\"Status\" = '{StatusAgendamento.Confirmado}'");

        modelBuilder.Entity<Agendamento>()
            .HasIndex(a => new { a.Status, a.LembreteEnviadoEmUtc, a.DataHoraInicio });

        modelBuilder.Entity<NotificacaoAgendamento>(entity =>
        {
            entity.HasOne(n => n.Agendamento).WithMany().HasForeignKey(n => n.AgendamentoId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(n => n.NovoAgendamento).WithMany().HasForeignKey(n => n.NovoAgendamentoId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(n => new { n.AgendamentoId, n.Tipo }).IsUnique();
            entity.HasIndex(n => n.EnviadoEmUtc);
        });

        modelBuilder.Entity<Barbeiro>()
            .HasIndex(b => b.Email)
            .IsUnique();

        modelBuilder.Entity<Cliente>()
            .HasIndex(c => c.Email)
            .IsUnique();

        modelBuilder.Entity<Cliente>()
            .Property(c => c.VersaoTermosAceitos)
            .HasMaxLength(20);

        modelBuilder.Entity<Barbearia>()
            .HasIndex(b => b.Nickname)
            .IsUnique();

        modelBuilder.Entity<Barbearia>()
            .HasOne<Barbeiro>()
            .WithMany()
            .HasForeignKey(b => b.BarbeiroId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Agendamento>()
            .HasOne<Cliente>()
            .WithMany()
            .HasForeignKey(a => a.ClienteId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<CodigoAutenticacao>()
            .HasIndex(c => new { c.Papel, c.Email })
            .IsUnique();
    }
}
