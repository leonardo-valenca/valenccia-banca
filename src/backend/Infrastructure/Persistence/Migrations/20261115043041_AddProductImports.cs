using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProductImports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ImportId",
                table: "StockMovements",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ProductImports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StoreId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ProductCount = table.Column<int>(type: "int", nullable: false),
                    VariantCount = table.Column<int>(type: "int", nullable: false),
                    PieceCount = table.Column<int>(type: "int", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductImports", x => x.Id);
                    table.UniqueConstraint("AK_ProductImports_StoreId_Id", x => new { x.StoreId, x.Id });
                    table.ForeignKey(
                        name: "FK_ProductImports_AspNetUsers_StoreId_CreatedByUserId",
                        columns: x => new { x.StoreId, x.CreatedByUserId },
                        principalTable: "AspNetUsers",
                        principalColumns: new[] { "StoreId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductImports_Stores_StoreId",
                        column: x => x.StoreId,
                        principalTable: "Stores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_StoreId_ImportId",
                table: "StockMovements",
                columns: new[] { "StoreId", "ImportId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockMovements_ImportReference",
                table: "StockMovements",
                sql: "([Type] = 'Import' AND [ImportId] IS NOT NULL) OR ([Type] <> 'Import' AND [ImportId] IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_ProductImports_StoreId_CreatedAtUtc",
                table: "ProductImports",
                columns: new[] { "StoreId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductImports_StoreId_CreatedByUserId",
                table: "ProductImports",
                columns: new[] { "StoreId", "CreatedByUserId" });

            migrationBuilder.AddForeignKey(
                name: "FK_StockMovements_ProductImports_StoreId_ImportId",
                table: "StockMovements",
                columns: new[] { "StoreId", "ImportId" },
                principalTable: "ProductImports",
                principalColumns: new[] { "StoreId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StockMovements_ProductImports_StoreId_ImportId",
                table: "StockMovements");

            migrationBuilder.DropTable(
                name: "ProductImports");

            migrationBuilder.DropIndex(
                name: "IX_StockMovements_StoreId_ImportId",
                table: "StockMovements");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StockMovements_ImportReference",
                table: "StockMovements");

            migrationBuilder.DropColumn(
                name: "ImportId",
                table: "StockMovements");
        }
    }
}
