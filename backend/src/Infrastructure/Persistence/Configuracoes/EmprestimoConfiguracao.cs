using Domain.Catalogo;
using Domain.Emprestimos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configuracoes;

public sealed class EmprestimoConfiguracao : IEntityTypeConfiguration<Emprestimo>
{
    public void Configure(EntityTypeBuilder<Emprestimo> builder)
    {
        builder.ToTable("emprestimos");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.ExemplarId).IsRequired();
        builder.Property(e => e.LeitorId).IsRequired();
        builder.Property(e => e.DataEmprestimo).IsRequired();
        builder.Property(e => e.DataPrevista).IsRequired();
        builder.Property(e => e.DataDevolucao);
        builder.Property(e => e.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();

        // O histórico segue o exemplar e o leitor: é apagado junto com eles.
        builder.HasOne<Exemplar>()
            .WithMany()
            .HasForeignKey(e => e.ExemplarId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Leitor>()
            .WithMany()
            .HasForeignKey(e => e.LeitorId)
            .OnDelete(DeleteBehavior.Cascade);

        // Sustenta a contagem de ativos do leitor (limite) e a verificação de atraso.
        builder.HasIndex(e => new { e.LeitorId, e.Estado });

        // Defesa no banco: no máximo um empréstimo ativo por exemplar, mesmo se o bloqueio de linha falhar.
        builder.HasIndex(e => e.ExemplarId)
            .HasFilter("\"Estado\" = 'Ativo'")
            .IsUnique();
    }
}
