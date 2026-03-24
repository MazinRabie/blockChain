using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EContract_blockChain_demo.Migrations
{
    /// <inheritdoc />
    public partial class AddOtsFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Blockchain",
                table: "ContractRecords");

            migrationBuilder.DropColumn(
                name: "TransactionId",
                table: "ContractRecords");

            migrationBuilder.AddColumn<byte[]>(
                name: "OtsFileBytes",
                table: "ContractRecords",
                type: "varbinary(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OtsFileBytes",
                table: "ContractRecords");

            migrationBuilder.AddColumn<string>(
                name: "Blockchain",
                table: "ContractRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TransactionId",
                table: "ContractRecords",
                type: "nvarchar(max)",
                nullable: true);
        }
    }
}
