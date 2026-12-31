using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.SqliteMigrations.Migrations;

/// <inheritdoc />
public partial class _20261231105709_StockPrecision : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(name: "OpeningQuantity", table: "StockLots", type: "TEXT", precision: 28, scale: 12, nullable: false, defaultValue: 0m);
        migrationBuilder.AddColumn<decimal>(name: "RemainingQuantity", table: "StockLots", type: "TEXT", precision: 28, scale: 12, nullable: false, defaultValue: 0m);
        migrationBuilder.AddColumn<decimal>(name: "DeltaQuantity", table: "StockMovements", type: "TEXT", precision: 28, scale: 12, nullable: false, defaultValue: 0m);
        migrationBuilder.Sql("UPDATE [StockLots] SET [OpeningQuantity] = CASE WHEN [OpeningMilliunits] < 0 THEN '-' ELSE '' END || CAST(ABS([OpeningMilliunits]) / 1000 AS TEXT) || '.' || printf('%03d', ABS([OpeningMilliunits]) % 1000);");
        migrationBuilder.Sql("UPDATE [StockLots] SET [RemainingQuantity] = CASE WHEN [RemainingMilliunits] < 0 THEN '-' ELSE '' END || CAST(ABS([RemainingMilliunits]) / 1000 AS TEXT) || '.' || printf('%03d', ABS([RemainingMilliunits]) % 1000);");
        migrationBuilder.Sql("UPDATE [StockMovements] SET [DeltaQuantity] = CASE WHEN [DeltaMilliunits] < 0 THEN '-' ELSE '' END || CAST(ABS([DeltaMilliunits]) / 1000 AS TEXT) || '.' || printf('%03d', ABS([DeltaMilliunits]) % 1000);");
        migrationBuilder.DropColumn(name: "OpeningMilliunits", table: "StockLots");
        migrationBuilder.DropColumn(name: "RemainingMilliunits", table: "StockLots");
        migrationBuilder.DropColumn(name: "DeltaMilliunits", table: "StockMovements");
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        throw new System.NotSupportedException("Precision rollback would truncate fractional stock. Restore a verified backup instead.");
}
