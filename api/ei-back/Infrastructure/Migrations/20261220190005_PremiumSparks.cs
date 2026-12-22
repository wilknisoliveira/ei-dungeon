using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ei_back.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PremiumSparks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "period_id",
                table: "support_tickets",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "reviewed_at",
                table: "support_tickets",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "used_at_request",
                table: "support_tickets",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "used_at_review",
                table: "support_tickets",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "alert_sent_at",
                table: "spark_settings",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "coverage_checked_at",
                table: "spark_settings",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "deficit",
                table: "spark_settings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "demand",
                table: "spark_settings",
                type: "integer",
                nullable: false,
                defaultValue: 75);

            migrationBuilder.AddColumn<string>(
                name: "last_alert",
                table: "spark_settings",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "margin",
                table: "spark_settings",
                type: "integer",
                nullable: false,
                defaultValue: 20);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "observed_at",
                table: "spark_settings",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "provider_usd",
                table: "spark_settings",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "refresh_failed",
                table: "spark_settings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "usage_at_observation",
                table: "spark_settings",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AlterColumn<Guid>(
                name: "cycle_id",
                table: "spark_grant",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<bool>(
                name: "blocked",
                table: "spark_grant",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "restored",
                table: "spark_grant",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "revoked",
                table: "spark_grant",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "subscriber_refill",
                table: "spark_grant",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "was_disputed",
                table: "spark_grant",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "billing_receipt",
                columns: table => new
                {
                    id = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_billing_receipt", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "premium_account",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<string>(type: "text", nullable: false),
                    subscription_id = table.Column<string>(type: "text", nullable: true),
                    session_id = table.Column<string>(type: "text", nullable: true),
                    locale = table.Column<string>(type: "text", nullable: false),
                    currency = table.Column<string>(type: "text", nullable: false),
                    state = table.Column<string>(type: "text", nullable: false),
                    attempt_id = table.Column<Guid>(type: "uuid", nullable: false),
                    failed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_payment = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_premium_account", x => x.user_id);
                });

            migrationBuilder.CreateTable(
                name: "premium_payment",
                columns: table => new
                {
                    grant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    invoice_id = table.Column<string>(type: "text", nullable: false),
                    payment_intent_id = table.Column<string>(type: "text", nullable: false),
                    subscription_id = table.Column<string>(type: "text", nullable: false),
                    currency = table.Column<string>(type: "text", nullable: false),
                    paid_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    is_first_purchase = table.Column<bool>(type: "boolean", nullable: false),
                    refunded = table.Column<bool>(type: "boolean", nullable: false),
                    disputed = table.Column<bool>(type: "boolean", nullable: false),
                    dispute_id = table.Column<string>(type: "text", nullable: true),
                    remaining_duration = table.Column<TimeSpan>(type: "interval", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_premium_payment", x => x.grant_id);
                    table.ForeignKey(
                        name: "FK_premium_payment_spark_grant_grant_id",
                        column: x => x.grant_id,
                        principalTable: "spark_grant",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "subscription_notice",
                columns: table => new
                {
                    key = table.Column<string>(type: "text", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    locale = table.Column<string>(type: "text", nullable: false),
                    kind = table.Column<string>(type: "text", nullable: false),
                    due_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    sent_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    canceled = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_subscription_notice", x => x.key);
                });

            migrationBuilder.CreateIndex(
                name: "IX_premium_account_customer_id",
                table: "premium_account",
                column: "customer_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_premium_account_subscription_id",
                table: "premium_account",
                column: "subscription_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_premium_payment_invoice_id",
                table: "premium_payment",
                column: "invoice_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_premium_payment_payment_intent_id",
                table: "premium_payment",
                column: "payment_intent_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_premium_payment_user_id_paid_at",
                table: "premium_payment",
                columns: new[] { "user_id", "paid_at" });

            migrationBuilder.CreateIndex(
                name: "IX_subscription_notice_due_at",
                table: "subscription_notice",
                column: "due_at",
                filter: "sent_at IS NULL AND NOT canceled");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "billing_receipt");

            migrationBuilder.DropTable(
                name: "premium_account");

            migrationBuilder.DropTable(
                name: "premium_payment");

            migrationBuilder.DropTable(
                name: "subscription_notice");

            migrationBuilder.DropColumn(
                name: "period_id",
                table: "support_tickets");

            migrationBuilder.DropColumn(
                name: "reviewed_at",
                table: "support_tickets");

            migrationBuilder.DropColumn(
                name: "used_at_request",
                table: "support_tickets");

            migrationBuilder.DropColumn(
                name: "used_at_review",
                table: "support_tickets");

            migrationBuilder.DropColumn(
                name: "alert_sent_at",
                table: "spark_settings");

            migrationBuilder.DropColumn(
                name: "coverage_checked_at",
                table: "spark_settings");

            migrationBuilder.DropColumn(
                name: "deficit",
                table: "spark_settings");

            migrationBuilder.DropColumn(
                name: "demand",
                table: "spark_settings");

            migrationBuilder.DropColumn(
                name: "last_alert",
                table: "spark_settings");

            migrationBuilder.DropColumn(
                name: "margin",
                table: "spark_settings");

            migrationBuilder.DropColumn(
                name: "observed_at",
                table: "spark_settings");

            migrationBuilder.DropColumn(
                name: "provider_usd",
                table: "spark_settings");

            migrationBuilder.DropColumn(
                name: "refresh_failed",
                table: "spark_settings");

            migrationBuilder.DropColumn(
                name: "usage_at_observation",
                table: "spark_settings");

            migrationBuilder.DropColumn(
                name: "blocked",
                table: "spark_grant");

            migrationBuilder.DropColumn(
                name: "restored",
                table: "spark_grant");

            migrationBuilder.DropColumn(
                name: "revoked",
                table: "spark_grant");

            migrationBuilder.DropColumn(
                name: "subscriber_refill",
                table: "spark_grant");

            migrationBuilder.DropColumn(
                name: "was_disputed",
                table: "spark_grant");

            migrationBuilder.AlterColumn<Guid>(
                name: "cycle_id",
                table: "spark_grant",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
