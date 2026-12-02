using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MYAcademy_IdentityEmail.Migrations
{
    /// <inheritdoc />
    public partial class mig6_PersonalLabels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ReceiverCategoryId",
                table: "Messages",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Messages_ReceiverCategoryId",
                table: "Messages",
                column: "ReceiverCategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_Categories_ReceiverCategoryId",
                table: "Messages",
                column: "ReceiverCategoryId",
                principalTable: "Categories",
                principalColumn: "CategoryID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Messages_Categories_ReceiverCategoryId",
                table: "Messages");

            migrationBuilder.DropIndex(
                name: "IX_Messages_ReceiverCategoryId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "ReceiverCategoryId",
                table: "Messages");
        }
    }
}
