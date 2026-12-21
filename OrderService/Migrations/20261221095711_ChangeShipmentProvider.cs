using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrderService.Migrations;

/// <inheritdoc />
public partial class _20261221095711_ChangeShipmentProvider : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "provider_id",
            table: "shipment");

        migrationBuilder.DropColumn(
            name: "provider_name",
            table: "shipment");

        migrationBuilder.AddColumn<Guid>(
            name: "ShipmentProvicerProviderId",
            table: "shipment",
            type: "uuid",
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

        migrationBuilder.CreateTable(
            name: "shipment_provider",
            columns: table => new
            {
                provider_id = table.Column<Guid>(type: "uuid", maxLength: 100, nullable: false),
                provider_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_shipment_provider", x => x.provider_id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_shipment_ShipmentProvicerProviderId",
            table: "shipment",
            column: "ShipmentProvicerProviderId");

        migrationBuilder.AddForeignKey(
            name: "FK_shipment_shipment_provider_ShipmentProvicerProviderId",
            table: "shipment",
            column: "ShipmentProvicerProviderId",
            principalTable: "shipment_provider",
            principalColumn: "provider_id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_shipment_shipment_provider_ShipmentProvicerProviderId",
            table: "shipment");

        migrationBuilder.DropTable(
            name: "shipment_provider");

        migrationBuilder.DropIndex(
            name: "IX_shipment_ShipmentProvicerProviderId",
            table: "shipment");

        migrationBuilder.DropColumn(
            name: "ShipmentProvicerProviderId",
            table: "shipment");

        migrationBuilder.AddColumn<Guid>(
            name: "provider_id",
            table: "shipment",
            type: "uuid",
            maxLength: 100,
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

        migrationBuilder.AddColumn<string>(
            name: "provider_name",
            table: "shipment",
            type: "character varying(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "");
    }
}
