using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITHelpDesk.ServiceDesk.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgentCommandRetries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MaxRetryCount",
                schema: "ops",
                table: "Commands",
                type: "int",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<int>(
                name: "RetryCount",
                schema: "ops",
                table: "Commands",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MaxRetryCount",
                schema: "ops",
                table: "Commands");

            migrationBuilder.DropColumn(
                name: "RetryCount",
                schema: "ops",
                table: "Commands");
        }
    }
}
