using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueDocumentHashIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_application_documents_job_application_id",
                table: "application_documents");

            migrationBuilder.CreateIndex(
                name: "ix_application_documents_job_application_id_hash",
                table: "application_documents",
                columns: new[] { "job_application_id", "hash" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_application_documents_job_application_id_hash",
                table: "application_documents");

            migrationBuilder.CreateIndex(
                name: "ix_application_documents_job_application_id",
                table: "application_documents",
                column: "job_application_id");
        }
    }
}
