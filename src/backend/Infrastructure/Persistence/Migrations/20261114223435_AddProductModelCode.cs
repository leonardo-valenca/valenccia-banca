using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProductModelCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ModelCode",
                table: "Products",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            // Products created before the model code existed get a generated one, numbered within
            // each store in the order they were created, so the column can be required and unique.
            migrationBuilder.Sql(
                """
                WITH Numbered AS (
                    SELECT [ModelCode], ROW_NUMBER() OVER (PARTITION BY [StoreId] ORDER BY [CreatedAtUtc], [Id]) AS [Position]
                    FROM [Products]
                )
                UPDATE Numbered
                SET [ModelCode] = CONCAT('MOD-', CASE
                    WHEN [Position] < 10000 THEN RIGHT(CONCAT('000', [Position]), 4)
                    ELSE CAST([Position] AS varchar(20))
                END);
                """);

            migrationBuilder.AlterColumn<string>(
                name: "ModelCode",
                table: "Products",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Products_StoreId_ModelCode",
                table: "Products",
                columns: new[] { "StoreId", "ModelCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Products_StoreId_ModelCode",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "ModelCode",
                table: "Products");
        }
    }
}
