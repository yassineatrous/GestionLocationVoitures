using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionLocationVoitures.Migrations
{
    /// <inheritdoc />
    public partial class AddPasswordToPersonne : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MotDePasseHash",
                table: "Clients",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "MotDePasseHash",
                table: "Agents",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MotDePasseHash",
                table: "Clients");

            migrationBuilder.DropColumn(
                name: "MotDePasseHash",
                table: "Agents");
        }
    }
}
