using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradeFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SyncJournalEntryModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Reference",
                table: "JournalEntries",
                newName: "JournalNo");

            migrationBuilder.RenameIndex(
                name: "IX_JournalEntries_TenantId_Reference",
                table: "JournalEntries",
                newName: "IX_JournalEntries_TenantId_JournalNo");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "JournalNo",
                table: "JournalEntries",
                newName: "Reference");

            migrationBuilder.RenameIndex(
                name: "IX_JournalEntries_TenantId_JournalNo",
                table: "JournalEntries",
                newName: "IX_JournalEntries_TenantId_Reference");
        }
    }
}
