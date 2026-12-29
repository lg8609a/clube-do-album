using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClubeDoAlbum.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddReviewRepliesAndVotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "avaliacao_respostas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AvaliacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Texto = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_avaliacao_respostas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_avaliacao_respostas_avaliacoes_AvaliacaoId",
                        column: x => x.AvaliacaoId,
                        principalTable: "avaliacoes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_avaliacao_respostas_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "avaliacao_votos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AvaliacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Valor = table.Column<short>(type: "smallint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_avaliacao_votos", x => x.Id);
                    table.CheckConstraint("CK_avaliacao_votos_valor", "\"Valor\" IN (-1, 1)");
                    table.ForeignKey(
                        name: "FK_avaliacao_votos_avaliacoes_AvaliacaoId",
                        column: x => x.AvaliacaoId,
                        principalTable: "avaliacoes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_avaliacao_votos_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_avaliacao_respostas_AvaliacaoId_CreatedAt",
                table: "avaliacao_respostas",
                columns: new[] { "AvaliacaoId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_avaliacao_respostas_UserId",
                table: "avaliacao_respostas",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_avaliacao_votos_AvaliacaoId_UserId",
                table: "avaliacao_votos",
                columns: new[] { "AvaliacaoId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_avaliacao_votos_UserId",
                table: "avaliacao_votos",
                column: "UserId");

            migrationBuilder.Sql("ALTER TABLE public.avaliacao_respostas ENABLE ROW LEVEL SECURITY;");
            migrationBuilder.Sql("ALTER TABLE public.avaliacao_votos ENABLE ROW LEVEL SECURITY;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "avaliacao_respostas");

            migrationBuilder.DropTable(
                name: "avaliacao_votos");
        }
    }
}
