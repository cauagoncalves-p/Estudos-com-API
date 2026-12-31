using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EquipamentosApi.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarExcluido : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Excluido",
                table: "Equipamentos",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Excluido",
                table: "Equipamentos");
        }
    }
}
