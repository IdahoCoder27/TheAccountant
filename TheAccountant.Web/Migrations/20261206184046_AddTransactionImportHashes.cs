using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TheAccountant.Migrations
{
    /// <inheritdoc />
    public partial class AddTransactionImportHashes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TransactionImportHashes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TransactionId = table.Column<int>(type: "int", nullable: false),
                    Hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransactionImportHashes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransactionImportHashes_Transactions_TransactionId",
                        column: x => x.TransactionId,
                        principalTable: "Transactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TransactionImportHashes_Hash",
                table: "TransactionImportHashes",
                column: "Hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransactionImportHashes_TransactionId",
                table: "TransactionImportHashes",
                column: "TransactionId");

            migrationBuilder.Sql(
    """
    INSERT INTO TransactionImportHashes
    (
        TransactionId,
        Hash,
        CreatedUtc
    )
    SELECT
        Id,
        ImportHash,
        CreatedUtc
    FROM Transactions
    WHERE ImportHash IS NOT NULL
      AND LTRIM(RTRIM(ImportHash)) <> N'';
    """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TransactionImportHashes");
        }
    }
}
