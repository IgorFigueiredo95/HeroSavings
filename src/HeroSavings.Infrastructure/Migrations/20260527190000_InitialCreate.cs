using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HeroSavings.Infrastructure.Migrations;

public partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "movement_types",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                direction = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_movement_types", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "transactions",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                movement_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_transactions", x => x.id);
                table.ForeignKey(
                    name: "fk_transactions_movement_types_movement_type_id",
                    column: x => x.movement_type_id,
                    principalTable: "movement_types",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_movement_types_name_direction",
            table: "movement_types",
            columns: new[] { "name", "direction" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_transactions_currency",
            table: "transactions",
            column: "currency");

        migrationBuilder.CreateIndex(
            name: "ix_transactions_movement_type_id",
            table: "transactions",
            column: "movement_type_id");

        migrationBuilder.CreateIndex(
            name: "ix_transactions_occurred_at",
            table: "transactions",
            column: "occurred_at");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "transactions");
        migrationBuilder.DropTable(name: "movement_types");
    }
}
