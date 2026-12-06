using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TheAccountant.Migrations
{
    /// <inheritdoc />
    public partial class AddCategoryRelationships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CategoryId",
                table: "Transactions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CategoryId",
                table: "CategoryRules",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_CategoryId",
                table: "Transactions",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_CategoryRules_CategoryId",
                table: "CategoryRules",
                column: "CategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_CategoryRules_Categories_CategoryId",
                table: "CategoryRules",
                column: "CategoryId",
                principalTable: "Categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Transactions_Categories_CategoryId",
                table: "Transactions",
                column: "CategoryId",
                principalTable: "Categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql(
    """
    UPDATE t
    SET t.CategoryId = c.Id
    FROM Transactions t
    INNER JOIN Accounts a
        ON a.Id = t.AccountId
    INNER JOIN Categories c
        ON c.UserId = a.UserId
        AND c.Name = LTRIM(RTRIM(t.Category))
    WHERE t.Category IS NOT NULL
      AND LTRIM(RTRIM(t.Category)) <> N''
      AND UPPER(LTRIM(RTRIM(t.Category))) <> N'UNCATEGORIZED';

    UPDATE r
    SET r.CategoryId = c.Id
    FROM CategoryRules r
    INNER JOIN Categories c
        ON c.UserId = r.UserId
        AND c.Name = LTRIM(RTRIM(r.Category));

    IF EXISTS
    (
        SELECT 1
        FROM CategoryRules
        WHERE CategoryId IS NULL
    )
        THROW 50001, 'Unresolved category rule references.', 1;

    IF EXISTS
    (
        SELECT 1
        FROM Transactions
        WHERE CategoryId IS NULL
          AND Category IS NOT NULL
          AND LTRIM(RTRIM(Category)) <> N''
          AND UPPER(LTRIM(RTRIM(Category))) <> N'UNCATEGORIZED'
    )
        THROW 50002, 'Unresolved transaction category references.', 1;
    """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CategoryRules_Categories_CategoryId",
                table: "CategoryRules");

            migrationBuilder.DropForeignKey(
                name: "FK_Transactions_Categories_CategoryId",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_CategoryId",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_CategoryRules_CategoryId",
                table: "CategoryRules");

            migrationBuilder.DropColumn(
                name: "CategoryId",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "CategoryId",
                table: "CategoryRules");
        }
    }
}
