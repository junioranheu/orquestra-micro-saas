using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Orquestra.Infrastructure.Data;

#nullable disable

namespace Orquestra.Infrastructure.Migrations
{
    [DbContext(typeof(Context))]
    [Migration("20261213225356_AddMercadoPagoFields")]
    public partial class AddMercadoPagoFields : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MercadoPagoPreapprovalId",
                table: "CompanyInvoices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MercadoPagoStatus",
                table: "CompanyInvoices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MercadoPagoPreapprovalId",
                table: "CompanyInvoices");

            migrationBuilder.DropColumn(
                name: "MercadoPagoStatus",
                table: "CompanyInvoices");
        }
    }
}