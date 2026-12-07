using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OpsFlow.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSlaAndEscalationEngine : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SLAPolicies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Priority = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ResponseTargetMinutes = table.Column<int>(type: "int", nullable: false),
                    ResolutionTargetMinutes = table.Column<int>(type: "int", nullable: false),
                    BusinessHoursOnly = table.Column<bool>(type: "bit", nullable: false),
                    BusinessStartHour = table.Column<int>(type: "int", nullable: false),
                    BusinessEndHour = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SLAPolicies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EscalationRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SLAPolicyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ThresholdPercent = table.Column<int>(type: "int", nullable: false),
                    ActionType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NotifyRoleName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EscalationRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EscalationRules_SLAPolicies_SLAPolicyId",
                        column: x => x.SLAPolicyId,
                        principalTable: "SLAPolicies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TicketSLAs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TicketId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SLAPolicyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ResponseDueAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ResolutionDueAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FirstRespondedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PausedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TotalPausedMinutes = table.Column<int>(type: "int", nullable: false),
                    LastThresholdReached = table.Column<int>(type: "int", nullable: false),
                    IsBreached = table.Column<bool>(type: "bit", nullable: false),
                    BreachedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TicketSLAs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TicketSLAs_SLAPolicies_SLAPolicyId",
                        column: x => x.SLAPolicyId,
                        principalTable: "SLAPolicies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TicketSLAs_Tickets_TicketId",
                        column: x => x.TicketId,
                        principalTable: "Tickets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SLAEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TicketSLAId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TicketId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ThresholdPercent = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SLAEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SLAEvents_TicketSLAs_TicketSLAId",
                        column: x => x.TicketSLAId,
                        principalTable: "TicketSLAs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EscalationRules_SLAPolicyId_ThresholdPercent",
                table: "EscalationRules",
                columns: new[] { "SLAPolicyId", "ThresholdPercent" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SLAEvents_OrganizationId_TicketId_CreatedAt",
                table: "SLAEvents",
                columns: new[] { "OrganizationId", "TicketId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SLAEvents_TicketSLAId",
                table: "SLAEvents",
                column: "TicketSLAId");

            migrationBuilder.CreateIndex(
                name: "IX_SLAPolicies_OrganizationId_Priority_IsActive",
                table: "SLAPolicies",
                columns: new[] { "OrganizationId", "Priority", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_TicketSLAs_OrganizationId_IsBreached_ResolutionDueAtUtc",
                table: "TicketSLAs",
                columns: new[] { "OrganizationId", "IsBreached", "ResolutionDueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_TicketSLAs_SLAPolicyId",
                table: "TicketSLAs",
                column: "SLAPolicyId");

            migrationBuilder.CreateIndex(
                name: "IX_TicketSLAs_TicketId",
                table: "TicketSLAs",
                column: "TicketId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EscalationRules");

            migrationBuilder.DropTable(
                name: "SLAEvents");

            migrationBuilder.DropTable(
                name: "TicketSLAs");

            migrationBuilder.DropTable(
                name: "SLAPolicies");
        }
    }
}
