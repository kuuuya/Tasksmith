using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FableTodo.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRecurrenceAndReminder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Recurrence",
                table: "Tasks",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                // 既存行が空文字だと enum 変換に失敗するため None を既定にする
                defaultValue: "None");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ReminderSentAt",
                table: "Tasks",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Recurrence",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "ReminderSentAt",
                table: "Tasks");
        }
    }
}
