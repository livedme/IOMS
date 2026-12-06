using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradeFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddJournalEntrySourceStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "Accounts",
                newName: "ChartOfAccounts");

            migrationBuilder.RenameIndex(
                name: "IX_Accounts_ParentAccountId",
                table: "ChartOfAccounts",
                newName: "IX_ChartOfAccounts_ParentAccountId");

            migrationBuilder.RenameIndex(
                name: "IX_Accounts_TenantId_Code",
                table: "ChartOfAccounts",
                newName: "IX_ChartOfAccounts_TenantId_Code");

            migrationBuilder.Sql("EXEC sp_rename N'PK_Accounts', N'PK_ChartOfAccounts', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'FK_Accounts_Accounts_ParentAccountId', N'FK_ChartOfAccounts_ChartOfAccounts_ParentAccountId', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'FK_Accounts_Tenants_TenantId', N'FK_ChartOfAccounts_Tenants_TenantId', N'OBJECT';");

            migrationBuilder.DropForeignKey(
                name: "FK_JournalEntryLines_Accounts_AccountId",
                table: "JournalEntryLines");

            migrationBuilder.DropIndex(
                name: "IX_JournalEntryLines_TenantId",
                table: "JournalEntryLines");

            migrationBuilder.RenameColumn(
                name: "AccountId",
                table: "JournalEntryLines",
                newName: "ChartOfAccountId");

            migrationBuilder.RenameIndex(
                name: "IX_JournalEntryLines_AccountId",
                table: "JournalEntryLines",
                newName: "IX_JournalEntryLines_ChartOfAccountId");

            migrationBuilder.AddColumn<Guid>(
                name: "CustomerId",
                table: "JournalEntryLines",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SupplierId",
                table: "JournalEntryLines",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SourceId",
                table: "JournalEntries",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourceType",
                table: "JournalEntries",
                type: "int",
                nullable: false,
                defaultValue: 9);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "JournalEntries",
                type: "int",
                nullable: false,
                defaultValue: 9);

            migrationBuilder.CreateIndex(
                name: "IX_JournalEntryLines_TenantId_ChartOfAccountId",
                table: "JournalEntryLines",
                columns: new[] { "TenantId", "ChartOfAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_JournalEntries_TenantId_SourceType_SourceId",
                table: "JournalEntries",
                columns: new[] { "TenantId", "SourceType", "SourceId" });

            migrationBuilder.AddForeignKey(
                name: "FK_JournalEntryLines_ChartOfAccounts_ChartOfAccountId",
                table: "JournalEntryLines",
                column: "ChartOfAccountId",
                principalTable: "ChartOfAccounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_JournalEntryLines_ChartOfAccounts_ChartOfAccountId",
                table: "JournalEntryLines");

            migrationBuilder.DropIndex(
                name: "IX_JournalEntryLines_TenantId_ChartOfAccountId",
                table: "JournalEntryLines");

            migrationBuilder.DropIndex(
                name: "IX_JournalEntries_TenantId_SourceType_SourceId",
                table: "JournalEntries");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                table: "JournalEntryLines");

            migrationBuilder.DropColumn(
                name: "SupplierId",
                table: "JournalEntryLines");

            migrationBuilder.DropColumn(
                name: "SourceId",
                table: "JournalEntries");

            migrationBuilder.DropColumn(
                name: "SourceType",
                table: "JournalEntries");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "JournalEntries");

            migrationBuilder.RenameColumn(
                name: "ChartOfAccountId",
                table: "JournalEntryLines",
                newName: "AccountId");

            migrationBuilder.RenameIndex(
                name: "IX_JournalEntryLines_ChartOfAccountId",
                table: "JournalEntryLines",
                newName: "IX_JournalEntryLines_AccountId");

            migrationBuilder.Sql("EXEC sp_rename N'PK_ChartOfAccounts', N'PK_Accounts', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'FK_ChartOfAccounts_ChartOfAccounts_ParentAccountId', N'FK_Accounts_Accounts_ParentAccountId', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'FK_ChartOfAccounts_Tenants_TenantId', N'FK_Accounts_Tenants_TenantId', N'OBJECT';");

            migrationBuilder.RenameIndex(
                name: "IX_ChartOfAccounts_ParentAccountId",
                table: "ChartOfAccounts",
                newName: "IX_Accounts_ParentAccountId");

            migrationBuilder.RenameIndex(
                name: "IX_ChartOfAccounts_TenantId_Code",
                table: "ChartOfAccounts",
                newName: "IX_Accounts_TenantId_Code");

            migrationBuilder.RenameTable(
                name: "ChartOfAccounts",
                newName: "Accounts");

            migrationBuilder.CreateIndex(
                name: "IX_JournalEntryLines_TenantId",
                table: "JournalEntryLines",
                column: "TenantId");

            migrationBuilder.AddForeignKey(
                name: "FK_JournalEntryLines_Accounts_AccountId",
                table: "JournalEntryLines",
                column: "AccountId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
