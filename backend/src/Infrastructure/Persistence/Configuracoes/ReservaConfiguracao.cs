using Domain.Catalogo;
using Domain.Reservas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configuracoes;

public sealed class ReservaConfiguracao : IEntityTypeConfiguration<Reserva>
{
    public void Configure(EntityTypeBuilder<Reserva> builder)
    {
        builder.ToTable("reservas");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.LivroId).IsRequired();
        builder.Property(r => r.LeitorId).IsRequired();
        builder.Property(r => r.CriadaEm).IsRequired();
        builder.Property(r => r.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(r => r.ExemplarId);
        builder.Property(r => r.PrazoRetirada);

        // A reserva segue o livro e o leitor: é apagada junto com eles.
        builder.HasOne<Livro>()
            .WithMany()
            .HasForeignKey(r => r.LivroId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Leitor>()
            .WithMany()
            .HasForeignKey(r => r.LeitorId)
            .OnDelete(DeleteBehavior.Cascade);

        // O exemplar reservado é só referência de histórico: remover o exemplar não apaga a reserva.
        builder.HasOne<Exemplar>()
            .WithMany()
            .HasForeignKey(r => r.ExemplarId)
            .OnDelete(DeleteBehavior.SetNull);

        // Sustenta a leitura da fila (ativas por livro) e a reavaliação de atendidas.
        builder.HasIndex(r => new { r.LivroId, r.Estado });
    }
}
