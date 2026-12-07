using Barbershop.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Barbearia> Barbearias => Set<Barbearia>();
    public DbSet<Profissional> Profissionais => Set<Profissional>();
    public DbSet<Servico> Servicos => Set<Servico>();
    public DbSet<Agendamento> Agendamentos => Set<Agendamento>();
    public DbSet<BloqueioHorario> BloqueiosHorario => Set<BloqueioHorario>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<CodigoAutenticacao> CodigosAutenticacao => Set<CodigoAutenticacao>();
    public DbSet<ImagemBarbearia> ImagensBarbearia => Set<ImagemBarbearia>();
    public DbSet<PacoteItem> PacoteItens => Set<PacoteItem>();
    public DbSet<AgendamentoItem> AgendamentoItens => Set<AgendamentoItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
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

        modelBuilder.Entity<Usuario>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<Barbearia>()
            .HasIndex(b => b.Nickname)
            .IsUnique();

        modelBuilder.Entity<CodigoAutenticacao>()
            .HasIndex(c => c.Email);
    }
}
