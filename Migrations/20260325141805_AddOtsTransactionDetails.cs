using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EContract_blockChain_demo.Migrations
{
    /// <inheritdoc />
    public partial class AddOtsTransactionDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MerkleRoot",
                table: "ContractRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TransactionId",
                table: "ContractRecords",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MerkleRoot",
                table: "ContractRecords");

            migrationBuilder.DropColumn(
                name: "TransactionId",
                table: "ContractRecords");
        }
    }
}
