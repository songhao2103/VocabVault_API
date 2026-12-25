using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VocabVault.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUserTopics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_word_topics_topics_TopicId",
                table: "word_topics");

            migrationBuilder.DropIndex(
                name: "IX_topics_Slug",
                table: "topics");

            migrationBuilder.AddColumn<Guid>(
                name: "UserId",
                table: "topics",
                type: "uuid",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "topics",
                keyColumn: "Id",
                keyValue: new Guid("87b8007b-bfe3-4e94-825f-027bde6b6dda"),
                column: "UserId",
                value: null);

            migrationBuilder.UpdateData(
                table: "topics",
                keyColumn: "Id",
                keyValue: new Guid("8fe1ee6e-7ae8-4a39-aca8-466decd257a1"),
                column: "UserId",
                value: null);

            migrationBuilder.UpdateData(
                table: "topics",
                keyColumn: "Id",
                keyValue: new Guid("98f54114-80eb-4630-bd28-6cb2ab5c4fd4"),
                column: "UserId",
                value: null);

            migrationBuilder.UpdateData(
                table: "topics",
                keyColumn: "Id",
                keyValue: new Guid("ce14f1c4-42a7-477e-bcfe-cec9671947d2"),
                column: "UserId",
                value: null);

            migrationBuilder.UpdateData(
                table: "topics",
                keyColumn: "Id",
                keyValue: new Guid("d11af51e-1089-4066-baf3-d73645dfbda8"),
                column: "UserId",
                value: null);

            migrationBuilder.UpdateData(
                table: "topics",
                keyColumn: "Id",
                keyValue: new Guid("ddb06687-5616-41be-bf88-0f139e054f64"),
                column: "UserId",
                value: null);

            migrationBuilder.CreateIndex(
                name: "IX_topics_Slug",
                table: "topics",
                column: "Slug",
                unique: true,
                filter: "\"UserId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_topics_UserId_Slug",
                table: "topics",
                columns: new[] { "UserId", "Slug" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_topics_users_UserId",
                table: "topics",
                column: "UserId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_word_topics_topics_TopicId",
                table: "word_topics",
                column: "TopicId",
                principalTable: "topics",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_topics_users_UserId",
                table: "topics");

            migrationBuilder.DropForeignKey(
                name: "FK_word_topics_topics_TopicId",
                table: "word_topics");

            migrationBuilder.DropIndex(
                name: "IX_topics_Slug",
                table: "topics");

            migrationBuilder.DropIndex(
                name: "IX_topics_UserId_Slug",
                table: "topics");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "topics");

            migrationBuilder.CreateIndex(
                name: "IX_topics_Slug",
                table: "topics",
                column: "Slug",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_word_topics_topics_TopicId",
                table: "word_topics",
                column: "TopicId",
                principalTable: "topics",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
