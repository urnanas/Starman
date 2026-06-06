using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Starman.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RenameUserNameColumn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Nome",
                table: "Users",
                newName: "Name");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Name",
                table: "Users",
                newName: "Nome");
        }
    }
}
