using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mnemo.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// FTS5 index over chunks. rowid = Chunks.Id. subject_id is stored (not searched) so every
    /// query can filter by subject inside the search itself. remove_diacritics 2 makes
    /// "regresion" match "regresión". The importer keeps this table in sync with Chunks.
    /// </summary>
    public partial class AddChunkFullTextSearch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE VIRTUAL TABLE ChunksFts USING fts5(
                    heading,
                    text,
                    subject_id UNINDEXED,
                    tokenize = 'unicode61 remove_diacritics 2'
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE ChunksFts;");
        }
    }
}
