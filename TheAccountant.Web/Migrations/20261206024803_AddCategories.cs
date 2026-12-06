using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TheAccountant.Migrations
{
    /// <inheritdoc />
    public partial class AddCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Categories_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
    name: "IX_Categories_UserId_Name",
    table: "Categories",
    columns: new[] { "UserId", "Name" },
    unique: true);

            // Populate the Categories table.
            migrationBuilder.Sql(
                """
                ;WITH DefaultCategories AS
                (
                    SELECT Name
                    FROM
                    (
                        VALUES
                            (N'Income'),
                            (N'Transfer'),
                            (N'Refund'),
                            (N'Groceries'),
                            (N'Dining'),
                            (N'Fuel'),
                            (N'RV'),
                            (N'Gaming'),
                            (N'Shopping'),
                            (N'Healthcare'),
                            (N'Insurance'),
                            (N'Utilities'),
                            (N'Phone'),
                            (N'Internet'),
                            (N'Subscriptions'),
                            (N'Entertainment'),
                            (N'Travel'),
                            (N'Personal Care'),
                            (N'Home'),
                            (N'Home Maintenance'),
                            (N'Mortgage'),
                            (N'Automotive'),
                            (N'Pets'),
                            (N'Education'),
                            (N'Gifts'),
                            (N'Hosting'),
                            (N'Taxes'),
                            (N'Bank Fees'),
                            (N'Overdraft Protection'),
                            (N'Other')
                    ) AS defaults(Name)
                ),
                CategoryNames AS
                (
                    SELECT u.Id AS UserId, d.Name
                    FROM AspNetUsers u
                    CROSS JOIN DefaultCategories d

                    UNION

                    SELECT a.UserId, LTRIM(RTRIM(t.Category))
                    FROM Transactions t
                    INNER JOIN Accounts a ON a.Id = t.AccountId
                    WHERE t.Category IS NOT NULL

                    UNION

                    SELECT r.UserId, LTRIM(RTRIM(r.Category))
                    FROM CategoryRules r
                )
                INSERT INTO Categories
                (
                    UserId,
                    Name,
                    IsActive,
                    SortOrder,
                    CreatedUtc
                )
                SELECT
                    UserId,
                    Name,
                    1,
                    100,
                    SYSUTCDATETIME()
                FROM CategoryNames
                WHERE Name <> N''
                  AND UPPER(Name) <> N'UNCATEGORIZED';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Categories");
        }
    }
}
