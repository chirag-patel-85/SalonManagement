using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.Api.Migrations;

/// <inheritdoc />
public partial class _20261231105705_StockPrecision : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<decimal>(name: "PackSize", table: "StockProducts", type: "decimal(28,12)", precision: 28, scale: 12, nullable: false, oldClrType: typeof(decimal), oldType: "decimal(19,6)", oldPrecision: 19, oldScale: 6);
        migrationBuilder.AddColumn<decimal>(name: "OpeningQuantity", table: "StockLots", type: "decimal(28,12)", precision: 28, scale: 12, nullable: false, defaultValue: 0m);
        migrationBuilder.AddColumn<decimal>(name: "RemainingQuantity", table: "StockLots", type: "decimal(28,12)", precision: 28, scale: 12, nullable: false, defaultValue: 0m);
        migrationBuilder.AddColumn<decimal>(name: "DeltaQuantity", table: "StockMovements", type: "decimal(28,12)", precision: 28, scale: 12, nullable: false, defaultValue: 0m);
        migrationBuilder.Sql("UPDATE [StockLots] SET [OpeningQuantity] = CAST([OpeningMilliunits] AS decimal(28,12)) / 1000;");
        migrationBuilder.Sql("UPDATE [StockLots] SET [RemainingQuantity] = CAST([RemainingMilliunits] AS decimal(28,12)) / 1000;");
        migrationBuilder.Sql("UPDATE [StockMovements] SET [DeltaQuantity] = CAST([DeltaMilliunits] AS decimal(28,12)) / 1000;");
        migrationBuilder.DropColumn(name: "OpeningMilliunits", table: "StockLots");
        migrationBuilder.DropColumn(name: "RemainingMilliunits", table: "StockLots");
        migrationBuilder.DropColumn(name: "DeltaMilliunits", table: "StockMovements");
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        throw new System.NotSupportedException("Precision rollback would truncate fractional stock. Restore a verified backup instead.");
}
