using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TheAccountant.Migrations
{
    /// <inheritdoc />
    public partial class RemoveLegacyCategoryColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
"""
    IF EXISTS
    (
        SELECT 1
        FROM Transactions t
        INNER JOIN Accounts a
            ON a.Id = t.AccountId
        LEFT JOIN Categories c
            ON c.Id = t.CategoryId
            AND c.UserId = a.UserId
        WHERE
        (
            t.CategoryId IS NOT NULL
            AND
            (
                c.Id IS NULL
                OR t.Category IS NULL
                OR c.Name <> LTRIM(RTRIM(t.Category))
            )
        )
        OR
        (
            t.CategoryId IS NULL
            AND NULLIF(LTRIM(RTRIM(t.Category)), N'') IS NOT NULL
            AND UPPER(LTRIM(RTRIM(t.Category))) <> N'UNCATEGORIZED'
        )
    )
        THROW 50001, 'Unresolved transaction categories.', 1;

    IF EXISTS
    (
        SELECT 1
        FROM CategoryRules r
        LEFT JOIN Categories c
            ON c.Id = r.CategoryId
            AND c.UserId = r.UserId
        WHERE c.Id IS NULL
           OR r.Category IS NULL
           OR c.Name <> LTRIM(RTRIM(r.Category))
    )
        THROW 50002, 'Unresolved category rules.', 1;
    """);

            migrationBuilder.DropColumn(
                name: "Category",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "CategoryRules");

            migrationBuilder.AlterColumn<int>(
                name: "CategoryId",
                table: "CategoryRules",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "Transactions",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CategoryId",
                table: "CategoryRules",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "CategoryRules",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql(
    """
    UPDATE t
    SET t.Category = c.Name
    FROM Transactions t
    INNER JOIN Categories c
        ON c.Id = t.CategoryId;

    UPDATE r
    SET r.Category = c.Name
    FROM CategoryRules r
    INNER JOIN Categories c
        ON c.Id = r.CategoryId;
    """);
        }
    }
}
