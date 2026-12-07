using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Estoque.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SimplificarCategoria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Categoria_Limite",
                table: "Categorias");

            migrationBuilder.DropColumn(
                name: "LimiteEstoque",
                table: "Categorias");

            migrationBuilder.AddColumn<DateOnly>(
                name: "DataCadastro",
                table: "Categorias",
                type: "date",
                nullable: false,
                defaultValueSql: "CURRENT_DATE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DataCadastro",
                table: "Categorias");

            migrationBuilder.AddColumn<int>(
                name: "LimiteEstoque",
                table: "Categorias",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Categoria_Limite",
                table: "Categorias",
                sql: "\"LimiteEstoque\" >= 0");
        }
    }
}
