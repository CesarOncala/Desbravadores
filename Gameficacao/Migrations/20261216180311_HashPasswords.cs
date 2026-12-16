using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Desbravadores.Migrations
{
    /// <summary>
    /// Renames the plaintext <c>password</c> column to <c>PasswordHash</c> and marks the existing
    /// plaintext values with the <c>legacy:</c> prefix. Those users are re-hashed with
    /// PasswordHasher on their next successful login (see UsuarioPasswordHasher).
    /// </summary>
    public partial class HashPasswords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "password",
                table: "Usuarios",
                newName: "PasswordHash");

            migrationBuilder.Sql(
                "UPDATE Usuarios SET PasswordHash = CONCAT('legacy:', PasswordHash) " +
                "WHERE PasswordHash IS NOT NULL AND PasswordHash <> '';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Only rows that were never re-hashed can be restored; hashed passwords cannot be reversed.
            migrationBuilder.Sql(
                "UPDATE Usuarios SET PasswordHash = SUBSTRING(PasswordHash, 8, LEN(PasswordHash)) " +
                "WHERE PasswordHash LIKE 'legacy:%';");

            migrationBuilder.RenameColumn(
                name: "PasswordHash",
                table: "Usuarios",
                newName: "password");
        }
    }
}
