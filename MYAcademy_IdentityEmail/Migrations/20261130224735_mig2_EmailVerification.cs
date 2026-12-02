using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MYAcademy_IdentityEmail.Migrations
{
    /// <inheritdoc />
    public partial class mig2_EmailVerification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Not: Messages.SendEMail → SenderEmail değişikliği SQL'de elle yapıldığı için RenameColumn kaldırıldı.

            migrationBuilder.AddColumn<DateTime>(
                name: "ValidCodeExpireDate",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ValidCodeFailCount",
                table: "AspNetUsers",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ValidCodeExpireDate",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "ValidCodeFailCount",
                table: "AspNetUsers");
        }
    }
}
