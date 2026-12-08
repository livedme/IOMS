using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradeFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class updt234 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // SourceId was introduced as uniqueidentifier, but the model now stores it as
            // nvarchar(450). EF's generated AlterColumn backfills NULLs with '' BEFORE the type
            // change, which SQL Server rejects for a uniqueidentifier column. Convert the type
            // first, backfill legacy rows from the journal number, then enforce NOT NULL.
            migrationBuilder.Sql(
                "DROP INDEX IF EXISTS [IX_JournalEntries_TenantId_SourceType_SourceId] ON [JournalEntries];");

            migrationBuilder.Sql(@"
DECLARE @df nvarchar(200);
SELECT @df = dc.name
FROM sys.default_constraints dc
INNER JOIN sys.columns c ON dc.parent_column_id = c.column_id AND dc.parent_object_id = c.object_id
WHERE dc.parent_object_id = OBJECT_ID(N'[JournalEntries]') AND c.name = N'SourceId';
IF @df IS NOT NULL EXEC(N'ALTER TABLE [JournalEntries] DROP CONSTRAINT ' + @df + ';');");

            migrationBuilder.Sql(
                "ALTER TABLE [JournalEntries] ALTER COLUMN [SourceId] nvarchar(450) NULL;");

            migrationBuilder.Sql(
                "UPDATE [JournalEntries] SET [SourceId] = [JournalNo] WHERE [SourceId] IS NULL OR LTRIM(RTRIM([SourceId])) = '';");

            migrationBuilder.Sql(
                "ALTER TABLE [JournalEntries] ALTER COLUMN [SourceId] nvarchar(450) NOT NULL;");

            migrationBuilder.Sql(
                "ALTER TABLE [JournalEntries] ADD DEFAULT N'' FOR [SourceId];");

            migrationBuilder.Sql(
                "CREATE INDEX [IX_JournalEntries_TenantId_SourceType_SourceId] ON [JournalEntries] ([TenantId], [SourceType], [SourceId]);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "SourceId",
                table: "JournalEntries",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");
        }
    }
}
