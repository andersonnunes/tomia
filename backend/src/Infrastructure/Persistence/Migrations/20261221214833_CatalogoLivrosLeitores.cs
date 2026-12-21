using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261221214833_CatalogoLivrosLeitores : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "leitores",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                cpf = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_leitores", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "livros",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Titulo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Autor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                isbn = table.Column<string>(type: "character varying(13)", maxLength: 13, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_livros", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "exemplares",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                LivroId = table.Column<Guid>(type: "uuid", nullable: false),
                Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_exemplares", x => x.Id);
                table.ForeignKey(
                    name: "FK_exemplares_livros_LivroId",
                    column: x => x.LivroId,
                    principalTable: "livros",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_exemplares_LivroId_Estado",
            table: "exemplares",
            columns: new[] { "LivroId", "Estado" });

        migrationBuilder.CreateIndex(
            name: "IX_leitores_cpf",
            table: "leitores",
            column: "cpf",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_livros_isbn",
            table: "livros",
            column: "isbn",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "exemplares");

        migrationBuilder.DropTable(
            name: "leitores");

        migrationBuilder.DropTable(
            name: "livros");
    }
}
