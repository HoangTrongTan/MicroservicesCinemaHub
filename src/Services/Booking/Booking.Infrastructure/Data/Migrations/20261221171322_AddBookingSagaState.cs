using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Booking.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingSagaState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Bookings_ShowtimeId_CustomerId",
                schema: "booking",
                table: "Bookings");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CheckedInAt",
                schema: "booking",
                table: "Bookings",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FailureReason",
                schema: "booking",
                table: "Bookings",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RefundedAt",
                schema: "booking",
                table: "Bookings",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "BookingSagaStates",
                schema: "booking",
                columns: table => new
                {
                    CorrelationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CurrentState = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ShowtimeId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    SeatCodes = table.Column<List<string>>(type: "text[]", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    VoucherCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    VoucherRedeemed = table.Column<bool>(type: "boolean", nullable: false),
                    PaymentTimeoutTokenId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    FailureReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingSagaStates", x => x.CorrelationId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_ShowtimeId_CustomerId",
                schema: "booking",
                table: "Bookings",
                columns: new[] { "ShowtimeId", "CustomerId" },
                unique: true,
                filter: "\"Status\" IN ('Pending', 'AwaitingPayment')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BookingSagaStates",
                schema: "booking");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_ShowtimeId_CustomerId",
                schema: "booking",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "CheckedInAt",
                schema: "booking",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "FailureReason",
                schema: "booking",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "RefundedAt",
                schema: "booking",
                table: "Bookings");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_ShowtimeId_CustomerId",
                schema: "booking",
                table: "Bookings",
                columns: new[] { "ShowtimeId", "CustomerId" },
                unique: true,
                filter: "\"Status\" = 'Pending'");
        }
    }
}
