using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261221223428_EmprestimoDevolucao : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "emprestimos",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ExemplarId = table.Column<Guid>(type: "uuid", nullable: false),
                LeitorId = table.Column<Guid>(type: "uuid", nullable: false),
                DataEmprestimo = table.Column<DateOnly>(type: "date", nullable: false),
                DataPrevista = table.Column<DateOnly>(type: "date", nullable: false),
                DataDevolucao = table.Column<DateOnly>(type: "date", nullable: true),
                Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_emprestimos", x => x.Id);
                table.ForeignKey(
                    name: "FK_emprestimos_exemplares_ExemplarId",
                    column: x => x.ExemplarId,
                    principalTable: "exemplares",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_emprestimos_leitores_LeitorId",
                    column: x => x.LeitorId,
                    principalTable: "leitores",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_emprestimos_ExemplarId",
            table: "emprestimos",
            column: "ExemplarId",
            unique: true,
            filter: "\"Estado\" = 'Ativo'");

        migrationBuilder.CreateIndex(
            name: "IX_emprestimos_LeitorId_Estado",
            table: "emprestimos",
            columns: new[] { "LeitorId", "Estado" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "emprestimos");
    }
}
