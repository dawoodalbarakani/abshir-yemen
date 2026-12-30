using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AbshirYemen.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SchemaUpdate20261230141942 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ApplicationAssignmentHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PreviousAssignedToUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssignedToUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    AssignedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationAssignmentHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApplicationAssignmentHistory_Applications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalTable: "Applications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ApplicationAssignmentHistory_AspNetUsers_AssignedByUserId",
                        column: x => x.AssignedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApplicationAssignmentHistory_AspNetUsers_AssignedToUserId",
                        column: x => x.AssignedToUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApplicationAssignmentHistory_AspNetUsers_PreviousAssignedTo~",
                        column: x => x.PreviousAssignedToUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApplicationAssignmentHistory_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationAssignmentHistory_ApplicationId_AssignedAt",
                table: "ApplicationAssignmentHistory",
                columns: new[] { "ApplicationId", "AssignedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationAssignmentHistory_AssignedByUserId",
                table: "ApplicationAssignmentHistory",
                column: "AssignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationAssignmentHistory_AssignedToUserId",
                table: "ApplicationAssignmentHistory",
                column: "AssignedToUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationAssignmentHistory_OrganizationId_AssignedToUserI~",
                table: "ApplicationAssignmentHistory",
                columns: new[] { "OrganizationId", "AssignedToUserId", "AssignedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationAssignmentHistory_PreviousAssignedToUserId",
                table: "ApplicationAssignmentHistory",
                column: "PreviousAssignedToUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApplicationAssignmentHistory");
        }
    }
}
