using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradeFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CompleteChartOfAccountsFeatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AccountMappings_TenantId",
                table: "AccountMappings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingPeriods_TenantId",
                table: "AccountingPeriods");

            migrationBuilder.AddColumn<Guid>(
                name: "CurrencyId",
                table: "ChartOfAccounts",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsContraAccount",
                table: "ChartOfAccounts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<string>(
                name: "MappingKey",
                table: "AccountMappings",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "IX_ChartOfAccounts_CurrencyId",
                table: "ChartOfAccounts",
                column: "CurrencyId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountMappings_TenantId_TransactionType_MappingKey",
                table: "AccountMappings",
                columns: new[] { "TenantId", "TransactionType", "MappingKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AccountingPeriods_TenantId_StartDate_EndDate",
                table: "AccountingPeriods",
                columns: new[] { "TenantId", "StartDate", "EndDate" });

            migrationBuilder.AddForeignKey(
                name: "FK_ChartOfAccounts_Currencies_CurrencyId",
                table: "ChartOfAccounts",
                column: "CurrencyId",
                principalTable: "Currencies",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChartOfAccounts_Currencies_CurrencyId",
                table: "ChartOfAccounts");

            migrationBuilder.DropIndex(
                name: "IX_ChartOfAccounts_CurrencyId",
                table: "ChartOfAccounts");

            migrationBuilder.DropIndex(
                name: "IX_AccountMappings_TenantId_TransactionType_MappingKey",
                table: "AccountMappings");

            migrationBuilder.DropIndex(
                name: "IX_AccountingPeriods_TenantId_StartDate_EndDate",
                table: "AccountingPeriods");

            migrationBuilder.DropColumn(
                name: "CurrencyId",
                table: "ChartOfAccounts");

            migrationBuilder.DropColumn(
                name: "IsContraAccount",
                table: "ChartOfAccounts");

            migrationBuilder.AlterColumn<string>(
                name: "MappingKey",
                table: "AccountMappings",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.CreateIndex(
                name: "IX_AccountMappings_TenantId",
                table: "AccountMappings",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountingPeriods_TenantId",
                table: "AccountingPeriods",
                column: "TenantId");
        }
    }
}
