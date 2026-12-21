using Domain.Catalogo;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configuracoes;

public sealed class LivroConfiguracao : IEntityTypeConfiguration<Livro>
{
    public void Configure(EntityTypeBuilder<Livro> builder)
    {
        builder.ToTable("livros");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.Titulo).HasMaxLength(200).IsRequired();
        builder.Property(l => l.Autor).HasMaxLength(200).IsRequired();

        builder.Property(l => l.Isbn)
            .HasConversion(i => i.Valor, valor => Isbn.Criar(valor))
            .HasColumnName("isbn")
            .HasMaxLength(13)
            .IsRequired();

        // Restrição de unicidade no banco: a checagem da aplicação não basta contra requisições concorrentes.
        builder.HasIndex(l => l.Isbn).IsUnique();
    }
}
