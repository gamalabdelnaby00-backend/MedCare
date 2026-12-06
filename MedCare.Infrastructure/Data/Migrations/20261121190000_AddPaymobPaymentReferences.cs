using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedCare.Infrastructure.Data.Migrations;

public sealed partial class AddPaymobPaymentReferences : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "PaymobOrderId",
            table: "Payments",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PaymobTransactionId",
            table: "Payments",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "PaymobExpiresAtUtc",
            table: "Payments",
            type: "datetime2",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Payments_PaymobOrderId",
            table: "Payments",
            column: "PaymobOrderId",
            unique: true,
            filter: "[PaymobOrderId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Payments_PaymobTransactionId",
            table: "Payments",
            column: "PaymobTransactionId",
            unique: true,
            filter: "[PaymobTransactionId] IS NOT NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_Payments_PaymobOrderId", table: "Payments");
        migrationBuilder.DropIndex(name: "IX_Payments_PaymobTransactionId", table: "Payments");
        migrationBuilder.DropColumn(name: "PaymobExpiresAtUtc", table: "Payments");
        migrationBuilder.DropColumn(name: "PaymobOrderId", table: "Payments");
        migrationBuilder.DropColumn(name: "PaymobTransactionId", table: "Payments");
    }
}
