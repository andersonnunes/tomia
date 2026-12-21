using Domain.Catalogo;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configuracoes;

public sealed class ExemplarConfiguracao : IEntityTypeConfiguration<Exemplar>
{
    public void Configure(EntityTypeBuilder<Exemplar> builder)
    {
        builder.ToTable("exemplares");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.LivroId).IsRequired();
        builder.Property(e => e.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();

        // Exemplares só existem enquanto o livro existe.
        builder.HasOne<Livro>()
            .WithMany()
            .HasForeignKey(e => e.LivroId)
            .OnDelete(DeleteBehavior.Cascade);

        // Sustenta a contagem de estoque por estado sem varrer a tabela inteira.
        builder.HasIndex(e => new { e.LivroId, e.Estado });
    }
}
