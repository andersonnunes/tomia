using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations;

// Primeira etapa da troca de CPF em texto claro por CPF cifrado. Esta migração é aditiva e não perde dados:
// - cpf deixa de ser obrigatório, para que novos leitores (com cpf_criptografado) possam ser gravados;
// - cpf_criptografado e cpf_indice são criados anuláveis, sem valor para os leitores existentes;
// - o índice único de cpf_indice é criado.
// Não copia nem remove o cpf. Isso é feito pelo passo de dados MigracaoCpfCriptografado na inicialização,
// que preenche as colunas novas, confere a contagem, remove cpf e só então torna as colunas obrigatórias.
public partial class _20261222140256_CpfCriptografado : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "cpf",
            table: "leitores",
            type: "character varying(11)",
            maxLength: 11,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(11)",
            oldMaxLength: 11);

        migrationBuilder.AddColumn<string>(
            name: "cpf_criptografado",
            table: "leitores",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "cpf_indice",
            table: "leitores",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_leitores_cpf_indice",
            table: "leitores",
            column: "cpf_indice",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Reverter exige restaurar cpf a partir do backup: depois do passo de dados, cpf já foi removido
        // e não pode ser recuperado sem a chave. Esta reversão só funciona enquanto cpf ainda existir.
        migrationBuilder.DropIndex(
            name: "IX_leitores_cpf_indice",
            table: "leitores");

        migrationBuilder.DropColumn(
            name: "cpf_indice",
            table: "leitores");

        migrationBuilder.DropColumn(
            name: "cpf_criptografado",
            table: "leitores");

        migrationBuilder.AlterColumn<string>(
            name: "cpf",
            table: "leitores",
            type: "character varying(11)",
            maxLength: 11,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(11)",
            oldMaxLength: 11,
            oldNullable: true);
    }
}
