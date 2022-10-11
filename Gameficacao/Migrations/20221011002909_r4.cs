using Microsoft.EntityFrameworkCore.Migrations;

namespace Desbravadores.Migrations
{
    public partial class r4 : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Atividades_UnidadeId",
                table: "Atividades",
                column: "UnidadeId");

            migrationBuilder.AddForeignKey(
                name: "FK_Atividades_Unidades_UnidadeId",
                table: "Atividades",
                column: "UnidadeId",
                principalTable: "Unidades",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Atividades_Unidades_UnidadeId",
                table: "Atividades");

            migrationBuilder.DropIndex(
                name: "IX_Atividades_UnidadeId",
                table: "Atividades");
        }
    }
}
