using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AbshirYemen.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SchemaUpdate20261230064939 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ProviderOrganizationId",
                table: "Services",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ApplicationAssignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignedToUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    AssignedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApplicationAssignments_Applications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalTable: "Applications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ApplicationAssignments_AspNetUsers_AssignedByUserId",
                        column: x => x.AssignedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApplicationAssignments_AspNetUsers_AssignedToUserId",
                        column: x => x.AssignedToUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApplicationAssignments_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Services_ProviderOrganizationId",
                table: "Services",
                column: "ProviderOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationAssignments_ApplicationId",
                table: "ApplicationAssignments",
                column: "ApplicationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationAssignments_AssignedByUserId",
                table: "ApplicationAssignments",
                column: "AssignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationAssignments_AssignedToUserId",
                table: "ApplicationAssignments",
                column: "AssignedToUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationAssignments_OrganizationId_AssignedToUserId_Assi~",
                table: "ApplicationAssignments",
                columns: new[] { "OrganizationId", "AssignedToUserId", "AssignedAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_Services_Organizations_ProviderOrganizationId",
                table: "Services",
                column: "ProviderOrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Services_Organizations_ProviderOrganizationId",
                table: "Services");

            migrationBuilder.DropTable(
                name: "ApplicationAssignments");

            migrationBuilder.DropIndex(
                name: "IX_Services_ProviderOrganizationId",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "ProviderOrganizationId",
                table: "Services");
        }
    }
}
