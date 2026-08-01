using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TicketManagement.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateRequestNoteEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "RequestNotes",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeletedById",
                table: "RequestNotes",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "RequestNotes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsPrivate",
                table: "RequestNotes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "RequestNotes",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "RequestNotes");

            migrationBuilder.DropColumn(
                name: "DeletedById",
                table: "RequestNotes");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "RequestNotes");

            migrationBuilder.DropColumn(
                name: "IsPrivate",
                table: "RequestNotes");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "RequestNotes");
        }
    }
}
