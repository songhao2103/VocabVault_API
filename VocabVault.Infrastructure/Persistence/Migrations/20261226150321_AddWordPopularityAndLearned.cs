using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VocabVault.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWordPopularityAndLearned : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsLearned",
                table: "words",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "Popularity",
                table: "words",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsLearned",
                table: "words");

            migrationBuilder.DropColumn(
                name: "Popularity",
                table: "words");
        }
    }
}
