using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrderService.Migrations;

/// <inheritdoc />
public partial class _20261221111716_AutosetUUidV7 : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<Guid>(
            name: "provider_id",
            table: "shipment_provider",
            type: "uuid",
            maxLength: 100,
            nullable: false,
            defaultValueSql: "uuidv7()",
            oldClrType: typeof(Guid),
            oldType: "uuid",
            oldMaxLength: 100);

        migrationBuilder.AlterColumn<Guid>(
            name: "shipment_id",
            table: "shipment",
            type: "uuid",
            nullable: false,
            defaultValueSql: "uuidv7()",
            oldClrType: typeof(Guid),
            oldType: "uuid");

        migrationBuilder.AlterColumn<Guid>(
            name: "line_id",
            table: "order_line",
            type: "uuid",
            nullable: false,
            defaultValueSql: "uuidv7()",
            oldClrType: typeof(Guid),
            oldType: "uuid");

        migrationBuilder.AlterColumn<Guid>(
            name: "order_id",
            table: "order",
            type: "uuid",
            nullable: false,
            defaultValueSql: "uuidv7()",
            oldClrType: typeof(Guid),
            oldType: "uuid");

        migrationBuilder.AlterColumn<Guid>(
            name: "customer_id",
            table: "customer",
            type: "uuid",
            nullable: false,
            defaultValueSql: "uuidv7()",
            oldClrType: typeof(Guid),
            oldType: "uuid");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<Guid>(
            name: "provider_id",
            table: "shipment_provider",
            type: "uuid",
            maxLength: 100,
            nullable: false,
            oldClrType: typeof(Guid),
            oldType: "uuid",
            oldMaxLength: 100,
            oldDefaultValueSql: "uuidv7()");

        migrationBuilder.AlterColumn<Guid>(
            name: "shipment_id",
            table: "shipment",
            type: "uuid",
            nullable: false,
            oldClrType: typeof(Guid),
            oldType: "uuid",
            oldDefaultValueSql: "uuidv7()");

        migrationBuilder.AlterColumn<Guid>(
            name: "line_id",
            table: "order_line",
            type: "uuid",
            nullable: false,
            oldClrType: typeof(Guid),
            oldType: "uuid",
            oldDefaultValueSql: "uuidv7()");

        migrationBuilder.AlterColumn<Guid>(
            name: "order_id",
            table: "order",
            type: "uuid",
            nullable: false,
            oldClrType: typeof(Guid),
            oldType: "uuid",
            oldDefaultValueSql: "uuidv7()");

        migrationBuilder.AlterColumn<Guid>(
            name: "customer_id",
            table: "customer",
            type: "uuid",
            nullable: false,
            oldClrType: typeof(Guid),
            oldType: "uuid",
            oldDefaultValueSql: "uuidv7()");
    }
}
