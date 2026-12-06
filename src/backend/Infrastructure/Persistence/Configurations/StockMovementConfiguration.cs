using Domain.Catalog;
using Domain.Sales;
using Domain.Stock;
using Domain.Stores;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    internal sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
    {
        public void Configure(EntityTypeBuilder<StockMovement> builder)
        {
            builder.ToTable("StockMovements", table =>
            {
                table.HasCheckConstraint("CK_StockMovements_Quantity", "[Quantity] <> 0");
                table.HasCheckConstraint("CK_StockMovements_BalanceAfter", "[BalanceAfter] >= 0");

                // Sale movements always point to their sale, and no other movement does.
                table.HasCheckConstraint(
                    "CK_StockMovements_SaleReference",
                    "([Type] IN ('Sale', 'SaleCancellation') AND [SaleId] IS NOT NULL) OR ([Type] NOT IN ('Sale', 'SaleCancellation') AND [SaleId] IS NULL)");

                // The same for import movements and their import.
                table.HasCheckConstraint(
                    "CK_StockMovements_ImportReference",
                    "([Type] = 'Import' AND [ImportId] IS NOT NULL) OR ([Type] <> 'Import' AND [ImportId] IS NULL)");
            });

            builder.HasKey(m => m.Id);
            builder.Property(m => m.Id).ValueGeneratedNever();

            builder.Property(m => m.Type)
                .HasConversion<string>()
                .HasMaxLength(20);

            builder.Property(m => m.Reason)
                .HasMaxLength(StockMovement.ReasonMaxLength);

            builder.HasIndex(m => new { m.StoreId, m.CreatedAtUtc });
            builder.HasIndex(m => new { m.StoreId, m.VariantId, m.CreatedAtUtc });

            builder.HasOne<Store>()
                .WithMany()
                .HasForeignKey(m => m.StoreId)
                .OnDelete(DeleteBehavior.Restrict);

            // Both keys include the store, so a movement can't point to a variant or an author of
            // another store. Restrict keeps a variant with history from being deleted.
            builder.HasOne<ProductVariant>()
                .WithMany()
                .HasForeignKey(m => new { m.StoreId, m.VariantId })
                .HasPrincipalKey(v => new { v.StoreId, v.Id })
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Sale>()
                .WithMany()
                .HasForeignKey(m => new { m.StoreId, m.SaleId })
                .HasPrincipalKey(s => new { s.StoreId, s.Id })
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<ProductImport>()
                .WithMany()
                .HasForeignKey(m => new { m.StoreId, m.ImportId })
                .HasPrincipalKey(i => new { i.StoreId, i.Id })
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<AppIdentityUser>()
                .WithMany()
                .HasForeignKey(m => new { m.StoreId, m.CreatedByUserId })
                .HasPrincipalKey(u => new { u.StoreId, u.Id })
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
