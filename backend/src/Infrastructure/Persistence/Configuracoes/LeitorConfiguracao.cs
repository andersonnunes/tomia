using Domain.Catalogo;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configuracoes;

public sealed class LeitorConfiguracao : IEntityTypeConfiguration<Leitor>
{
    public void Configure(EntityTypeBuilder<Leitor> builder)
    {
        builder.ToTable("leitores");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.Nome).HasMaxLength(200).IsRequired();

        // CPF guardado só com os 11 dígitos; a formatação fica na apresentação.
        builder.Property(l => l.Cpf)
            .HasConversion(c => c.Digitos, valor => Cpf.Criar(valor))
            .HasColumnName("cpf")
            .HasMaxLength(11)
            .IsRequired();

        builder.HasIndex(l => l.Cpf).IsUnique();
    }
}
