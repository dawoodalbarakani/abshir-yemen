using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AbshirYemen.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SchemaUpdate20261229234321 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ApplicationAttachments_ApplicationId",
                table: "ApplicationAttachments");

            migrationBuilder.AlterColumn<string>(
                name: "StorageKey",
                table: "ApplicationAttachments",
                type: "character varying(512)",
                maxLength: 512,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "FileName",
                table: "ApplicationAttachments",
                type: "character varying(255)",
                maxLength: 255,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "ContentType",
                table: "ApplicationAttachments",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<string>(
                name: "ReviewNote",
                table: "ApplicationAttachments",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ReviewedAt",
                table: "ApplicationAttachments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReviewedByUserId",
                table: "ApplicationAttachments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Sha256Checksum",
                table: "ApplicationAttachments",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "ApplicationAttachments",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationAttachments_ApplicationId_UploadedAt",
                table: "ApplicationAttachments",
                columns: new[] { "ApplicationId", "UploadedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationAttachments_ReviewedByUserId",
                table: "ApplicationAttachments",
                column: "ReviewedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationAttachments_Status",
                table: "ApplicationAttachments",
                column: "Status");

            migrationBuilder.AddForeignKey(
                name: "FK_ApplicationAttachments_AspNetUsers_ReviewedByUserId",
                table: "ApplicationAttachments",
                column: "ReviewedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ApplicationAttachments_AspNetUsers_ReviewedByUserId",
                table: "ApplicationAttachments");

            migrationBuilder.DropIndex(
                name: "IX_ApplicationAttachments_ApplicationId_UploadedAt",
                table: "ApplicationAttachments");

            migrationBuilder.DropIndex(
                name: "IX_ApplicationAttachments_ReviewedByUserId",
                table: "ApplicationAttachments");

            migrationBuilder.DropIndex(
                name: "IX_ApplicationAttachments_Status",
                table: "ApplicationAttachments");

            migrationBuilder.DropColumn(
                name: "ReviewNote",
                table: "ApplicationAttachments");

            migrationBuilder.DropColumn(
                name: "ReviewedAt",
                table: "ApplicationAttachments");

            migrationBuilder.DropColumn(
                name: "ReviewedByUserId",
                table: "ApplicationAttachments");

            migrationBuilder.DropColumn(
                name: "Sha256Checksum",
                table: "ApplicationAttachments");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "ApplicationAttachments");

            migrationBuilder.AlterColumn<string>(
                name: "StorageKey",
                table: "ApplicationAttachments",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(512)",
                oldMaxLength: 512);

            migrationBuilder.AlterColumn<string>(
                name: "FileName",
                table: "ApplicationAttachments",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(255)",
                oldMaxLength: 255);

            migrationBuilder.AlterColumn<string>(
                name: "ContentType",
                table: "ApplicationAttachments",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150);

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationAttachments_ApplicationId",
                table: "ApplicationAttachments",
                column: "ApplicationId");
        }
    }
}
