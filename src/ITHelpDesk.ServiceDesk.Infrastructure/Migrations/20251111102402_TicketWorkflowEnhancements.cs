using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITHelpDesk.ServiceDesk.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class TicketWorkflowEnhancements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "FirstResponseUtc",
                schema: "svc",
                table: "Ticket",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PendingReason",
                schema: "svc",
                table: "Ticket",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResolutionSummary",
                schema: "svc",
                table: "Ticket",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ResolvedUtc",
                schema: "svc",
                table: "Ticket",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FirstResponseUtc",
                schema: "svc",
                table: "Ticket");

            migrationBuilder.DropColumn(
                name: "PendingReason",
                schema: "svc",
                table: "Ticket");

            migrationBuilder.DropColumn(
                name: "ResolutionSummary",
                schema: "svc",
                table: "Ticket");

            migrationBuilder.DropColumn(
                name: "ResolvedUtc",
                schema: "svc",
                table: "Ticket");
        }
    }
}
