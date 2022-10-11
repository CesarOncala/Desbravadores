using Microsoft.EntityFrameworkCore.Migrations;

namespace Desbravadores.Migrations
{
    public partial class r2 : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AtividadeUsuario",
                columns: table => new
                {
                    AtividadesId = table.Column<int>(type: "int", nullable: false),
                    DesbravadoresId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AtividadeUsuario", x => new { x.AtividadesId, x.DesbravadoresId });
                    table.ForeignKey(
                        name: "FK_AtividadeUsuario_Atividades_AtividadesId",
                        column: x => x.AtividadesId,
                        principalTable: "Atividades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AtividadeUsuario_Usuarios_DesbravadoresId",
                        column: x => x.DesbravadoresId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AtividadeUsuario_DesbravadoresId",
                table: "AtividadeUsuario",
                column: "DesbravadoresId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AtividadeUsuario");
        }
    }
}
