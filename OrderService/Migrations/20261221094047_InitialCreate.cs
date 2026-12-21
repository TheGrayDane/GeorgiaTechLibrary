using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrderService.Migrations;

/// <inheritdoc />
public partial class _20261221094047_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "customer",
            columns: table => new
            {
                customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                address = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                postal_code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                city = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                email = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                phone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_customer", x => x.customer_id);
            });

        migrationBuilder.CreateTable(
            name: "shipment",
            columns: table => new
            {
                shipment_id = table.Column<Guid>(type: "uuid", nullable: false),
                provider_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                provider_id = table.Column<Guid>(type: "uuid", maxLength: 100, nullable: false),
                name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                address = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                postal_code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                city = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                email = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                phone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_shipment", x => x.shipment_id);
            });

        migrationBuilder.CreateTable(
            name: "order",
            columns: table => new
            {
                order_id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                order_line_count = table.Column<int>(type: "integer", nullable: false),
                quantity_total = table.Column<int>(type: "integer", nullable: false),
                reserved_total = table.Column<int>(type: "integer", nullable: false),
                total_amount = table.Column<decimal>(type: "numeric", nullable: false),
                total_discount = table.Column<decimal>(type: "numeric", nullable: false),
                CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                ShipmentId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_order", x => x.order_id);
                table.ForeignKey(
                    name: "FK_order_customer_CustomerId",
                    column: x => x.CustomerId,
                    principalTable: "customer",
                    principalColumn: "customer_id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_order_shipment_ShipmentId",
                    column: x => x.ShipmentId,
                    principalTable: "shipment",
                    principalColumn: "shipment_id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "order_line",
            columns: table => new
            {
                line_id = table.Column<Guid>(type: "uuid", nullable: false),
                line_number = table.Column<int>(type: "integer", nullable: false),
                product_id = table.Column<Guid>(type: "uuid", nullable: false),
                quantity = table.Column<int>(type: "integer", nullable: false),
                reserved = table.Column<int>(type: "integer", nullable: false),
                price = table.Column<decimal>(type: "numeric", nullable: false),
                discount = table.Column<decimal>(type: "numeric", nullable: false),
                Orderid = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_order_line", x => x.line_id);
                table.ForeignKey(
                    name: "FK_order_line_order_Orderid",
                    column: x => x.Orderid,
                    principalTable: "order",
                    principalColumn: "order_id");
            });

        migrationBuilder.CreateIndex(
            name: "IX_order_CustomerId",
            table: "order",
            column: "CustomerId");

        migrationBuilder.CreateIndex(
            name: "IX_order_ShipmentId",
            table: "order",
            column: "ShipmentId");

        migrationBuilder.CreateIndex(
            name: "IX_order_line_Orderid",
            table: "order_line",
            column: "Orderid");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "order_line");

        migrationBuilder.DropTable(
            name: "order");

        migrationBuilder.DropTable(
            name: "customer");

        migrationBuilder.DropTable(
            name: "shipment");
    }
}
