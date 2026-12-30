using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "learnledger");

            migrationBuilder.CreateTable(
                name: "customers",
                schema: "learnledger",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    contact = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    note = table.Column<string>(type: "text", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customers", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "credentials",
                schema: "learnledger",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    platform = table.Column<string>(type: "text", nullable: false),
                    username = table.Column<string>(type: "text", nullable: false),
                    password_ciphertext = table.Column<byte[]>(type: "bytea", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    note = table.Column<string>(type: "text", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_credentials", x => x.id);
                    table.ForeignKey(
                        name: "FK_credentials_customers_customer_id",
                        column: x => x.customer_id,
                        principalSchema: "learnledger",
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "orders",
                schema: "learnledger",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    credential_id = table.Column<Guid>(type: "uuid", nullable: true),
                    course_name = table.Column<string>(type: "text", nullable: false),
                    price = table.Column<long>(type: "bigint", nullable: false),
                    tool_cost = table.Column<long>(type: "bigint", nullable: false),
                    other_cost = table.Column<long>(type: "bigint", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    payment_status = table.Column<string>(type: "text", nullable: false),
                    paid_amount = table.Column<long>(type: "bigint", nullable: false),
                    received_date = table.Column<DateOnly>(type: "date", nullable: false),
                    deadline = table.Column<DateOnly>(type: "date", nullable: false),
                    completed_date = table.Column<DateOnly>(type: "date", nullable: true),
                    note = table.Column<string>(type: "text", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_orders", x => x.id);
                    table.CheckConstraint("valid_costs", "price >= 0 AND tool_cost >= 0 AND other_cost >= 0");
                    table.CheckConstraint("valid_payment", "(payment_status = 'chua-thu' AND paid_amount = 0) OR\n(payment_status = 'da-thu-du' AND paid_amount = price) OR\n(payment_status = 'da-coc' AND paid_amount > 0 AND paid_amount < price)");
                    table.CheckConstraint("valid_status", "status IN ('chua-lam','dang-lam','xong','huy')");
                    table.ForeignKey(
                        name: "FK_orders_credentials_credential_id",
                        column: x => x.credential_id,
                        principalSchema: "learnledger",
                        principalTable: "credentials",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_orders_customers_customer_id",
                        column: x => x.customer_id,
                        principalSchema: "learnledger",
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_credentials_customer_id",
                schema: "learnledger",
                table: "credentials",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_orders_credential_id",
                schema: "learnledger",
                table: "orders",
                column: "credential_id");

            migrationBuilder.CreateIndex(
                name: "IX_orders_customer_id",
                schema: "learnledger",
                table: "orders",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_orders_received_date",
                schema: "learnledger",
                table: "orders",
                column: "received_date");

            migrationBuilder.Sql("""
                REVOKE ALL ON SCHEMA learnledger FROM PUBLIC;
                GRANT USAGE ON SCHEMA learnledger TO learnledger_api;
                DO $$
                DECLARE relation text;
                BEGIN
                    FOREACH relation IN ARRAY ARRAY['customers','credentials','orders'] LOOP
                        EXECUTE format('ALTER TABLE learnledger.%I ENABLE ROW LEVEL SECURITY', relation);
                        EXECUTE format('GRANT SELECT, INSERT, UPDATE ON learnledger.%I TO learnledger_api', relation);
                        EXECUTE format('CREATE POLICY api_only ON learnledger.%I TO learnledger_api USING (true) WITH CHECK (true)', relation);
                    END LOOP;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "orders",
                schema: "learnledger");

            migrationBuilder.DropTable(
                name: "credentials",
                schema: "learnledger");

            migrationBuilder.DropTable(
                name: "customers",
                schema: "learnledger");
        }
    }
}
