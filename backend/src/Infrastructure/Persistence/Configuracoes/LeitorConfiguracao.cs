using Application.Catalogo;
using Domain.Catalogo;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configuracoes;

// Recebe o cifrador por construtor: a chave fica fora do domínio, e a conversão acontece só na persistência.
// Não implementa IEntityTypeConfiguration para não ser descoberta por ApplyConfigurationsFromAssembly, que exige construtor sem parâmetros.
public sealed class LeitorConfiguracao(ICifradorCpf cifrador)
{
    // Propriedade de sombra: o índice HMAC existe só no banco e é preenchido por TomiaDbContext.
    public const string PropriedadeIndice = "CpfIndice";

    public void Configurar(EntityTypeBuilder<Leitor> builder)
    {
        builder.ToTable("leitores");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.Nome).HasMaxLength(200).IsRequired();

        // O CPF é gravado cifrado (AES-256-GCM). Ao ler, decifra e revalida o CPF.
        builder.Property(l => l.Cpf)
            .HasConversion(
                c => cifrador.Cifrar(c.Digitos),
                cifrado => Cpf.Criar(cifrador.Decifrar(cifrado)))
            .HasColumnName("cpf_criptografado")
            .HasMaxLength(100)
            .IsRequired();

        // Unicidade e busca por CPF usam o índice HMAC, porque o cifrado muda a cada gravação.
        builder.Property<string>(PropriedadeIndice)
            .HasColumnName("cpf_indice")
            .HasMaxLength(64)
            .IsRequired();

        builder.HasIndex(PropriedadeIndice).IsUnique();
    }
}
