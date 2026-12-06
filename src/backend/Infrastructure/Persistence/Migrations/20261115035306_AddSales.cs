using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSales : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SaleId",
                table: "StockMovements",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StoreId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<int>(type: "int", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PaymentMethod = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(14,2)", precision: 14, scale: 2, nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CancelledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CancellationReason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sales", x => x.Id);
                    table.UniqueConstraint("AK_Sales_StoreId_Id", x => new { x.StoreId, x.Id });
                    table.CheckConstraint("CK_Sales_Number", "[Number] >= 1");
                    table.CheckConstraint("CK_Sales_Total", "[Total] >= 0");
                    table.ForeignKey(
                        name: "FK_Sales_AspNetUsers_StoreId_CancelledByUserId",
                        columns: x => new { x.StoreId, x.CancelledByUserId },
                        principalTable: "AspNetUsers",
                        principalColumns: new[] { "StoreId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Sales_AspNetUsers_StoreId_CreatedByUserId",
                        columns: x => new { x.StoreId, x.CreatedByUserId },
                        principalTable: "AspNetUsers",
                        principalColumns: new[] { "StoreId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Sales_Customers_StoreId_CustomerId",
                        columns: x => new { x.StoreId, x.CustomerId },
                        principalTable: "Customers",
                        principalColumns: new[] { "StoreId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Sales_Stores_StoreId",
                        column: x => x.StoreId,
                        principalTable: "Stores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SaleItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StoreId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SaleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VariantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SaleItems", x => x.Id);
                    table.CheckConstraint("CK_SaleItems_Quantity", "[Quantity] > 0");
                    table.CheckConstraint("CK_SaleItems_UnitPrice", "[UnitPrice] > 0");
                    table.ForeignKey(
                        name: "FK_SaleItems_ProductVariants_StoreId_VariantId",
                        columns: x => new { x.StoreId, x.VariantId },
                        principalTable: "ProductVariants",
                        principalColumns: new[] { "StoreId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SaleItems_Sales_StoreId_SaleId",
                        columns: x => new { x.StoreId, x.SaleId },
                        principalTable: "Sales",
                        principalColumns: new[] { "StoreId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SaleItems_Stores_StoreId",
                        column: x => x.StoreId,
                        principalTable: "Stores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_StoreId_SaleId",
                table: "StockMovements",
                columns: new[] { "StoreId", "SaleId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockMovements_SaleReference",
                table: "StockMovements",
                sql: "([Type] IN ('Sale', 'SaleCancellation') AND [SaleId] IS NOT NULL) OR ([Type] NOT IN ('Sale', 'SaleCancellation') AND [SaleId] IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_SaleItems_SaleId_VariantId",
                table: "SaleItems",
                columns: new[] { "SaleId", "VariantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SaleItems_StoreId_SaleId",
                table: "SaleItems",
                columns: new[] { "StoreId", "SaleId" });

            migrationBuilder.CreateIndex(
                name: "IX_SaleItems_StoreId_VariantId",
                table: "SaleItems",
                columns: new[] { "StoreId", "VariantId" });

            migrationBuilder.CreateIndex(
                name: "IX_Sales_StoreId_CancelledByUserId",
                table: "Sales",
                columns: new[] { "StoreId", "CancelledByUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_Sales_StoreId_CreatedAtUtc",
                table: "Sales",
                columns: new[] { "StoreId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Sales_StoreId_CreatedByUserId",
                table: "Sales",
                columns: new[] { "StoreId", "CreatedByUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_Sales_StoreId_CustomerId",
                table: "Sales",
                columns: new[] { "StoreId", "CustomerId" });

            migrationBuilder.CreateIndex(
                name: "IX_Sales_StoreId_Number",
                table: "Sales",
                columns: new[] { "StoreId", "Number" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_StockMovements_Sales_StoreId_SaleId",
                table: "StockMovements",
                columns: new[] { "StoreId", "SaleId" },
                principalTable: "Sales",
                principalColumns: new[] { "StoreId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StockMovements_Sales_StoreId_SaleId",
                table: "StockMovements");

            migrationBuilder.DropTable(
                name: "SaleItems");

            migrationBuilder.DropTable(
                name: "Sales");

            migrationBuilder.DropIndex(
                name: "IX_StockMovements_StoreId_SaleId",
                table: "StockMovements");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StockMovements_SaleReference",
                table: "StockMovements");

            migrationBuilder.DropColumn(
                name: "SaleId",
                table: "StockMovements");
        }
    }
}
