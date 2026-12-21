using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261221225215_ReservaLivros : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "reservas",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                LivroId = table.Column<Guid>(type: "uuid", nullable: false),
                LeitorId = table.Column<Guid>(type: "uuid", nullable: false),
                CriadaEm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                ExemplarId = table.Column<Guid>(type: "uuid", nullable: true),
                PrazoRetirada = table.Column<DateOnly>(type: "date", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_reservas", x => x.Id);
                table.ForeignKey(
                    name: "FK_reservas_exemplares_ExemplarId",
                    column: x => x.ExemplarId,
                    principalTable: "exemplares",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_reservas_leitores_LeitorId",
                    column: x => x.LeitorId,
                    principalTable: "leitores",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_reservas_livros_LivroId",
                    column: x => x.LivroId,
                    principalTable: "livros",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_reservas_ExemplarId",
            table: "reservas",
            column: "ExemplarId");

        migrationBuilder.CreateIndex(
            name: "IX_reservas_LeitorId",
            table: "reservas",
            column: "LeitorId");

        migrationBuilder.CreateIndex(
            name: "IX_reservas_LivroId_Estado",
            table: "reservas",
            columns: new[] { "LivroId", "Estado" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "reservas");
    }
}
