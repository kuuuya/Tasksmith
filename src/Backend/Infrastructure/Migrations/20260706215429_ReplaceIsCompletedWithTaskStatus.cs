using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FableTodo.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceIsCompletedWithTaskStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Tasks",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Todo");

            // 既存データの移行: 完了済みは Done、それ以外は Todo (ADR 0002)
            migrationBuilder.Sql(
                """
                UPDATE "Tasks" SET "Status" = 'Done' WHERE "IsCompleted" = TRUE;
                """);

            migrationBuilder.DropColumn(
                name: "IsCompleted",
                table: "Tasks");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsCompleted",
                table: "Tasks",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Done のみ完了扱いに戻す。InProgress / InReview の情報は失われる
            migrationBuilder.Sql(
                """
                UPDATE "Tasks" SET "IsCompleted" = TRUE WHERE "Status" = 'Done';
                """);

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Tasks");
        }
    }
}
