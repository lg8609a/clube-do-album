using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClubeDoAlbum.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddNotaCuradorToAlbum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NotaCurador",
                table: "albums",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NotaCurador",
                table: "albums");
        }
    }
}
