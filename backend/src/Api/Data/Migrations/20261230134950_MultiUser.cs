using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class MultiUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $guard$ BEGIN
                    IF EXISTS (SELECT 1 FROM learnledger.customers) OR EXISTS (SELECT 1 FROM learnledger.orders)
                       OR EXISTS (SELECT 1 FROM learnledger.credentials) THEN
                        RAISE EXCEPTION 'Assign existing ledger rows to verified owners before migration';
                    END IF;
                END $guard$;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_credentials_customers_customer_id",
                schema: "learnledger",
                table: "credentials");

            migrationBuilder.DropForeignKey(
                name: "FK_orders_credentials_credential_id",
                schema: "learnledger",
                table: "orders");

            migrationBuilder.DropForeignKey(
                name: "FK_orders_customers_customer_id",
                schema: "learnledger",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "IX_orders_credential_id",
                schema: "learnledger",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "IX_orders_customer_id",
                schema: "learnledger",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "IX_orders_received_date",
                schema: "learnledger",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "IX_credentials_customer_id",
                schema: "learnledger",
                table: "credentials");

            migrationBuilder.AddColumn<Guid>(
                name: "owner_id",
                schema: "learnledger",
                table: "orders",
                type: "uuid",
                nullable: false);

            migrationBuilder.AddColumn<Guid>(
                name: "owner_id",
                schema: "learnledger",
                table: "customers",
                type: "uuid",
                nullable: false);

            migrationBuilder.AddColumn<Guid>(
                name: "owner_id",
                schema: "learnledger",
                table: "credentials",
                type: "uuid",
                nullable: false);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_customers_owner_id_id",
                schema: "learnledger",
                table: "customers",
                columns: new[] { "owner_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_credentials_owner_id_id",
                schema: "learnledger",
                table: "credentials",
                columns: new[] { "owner_id", "id" });

            migrationBuilder.CreateTable(
                name: "users",
                schema: "learnledger",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    display_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    email_verified = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    password_hash = table.Column<string>(type: "text", nullable: false),
                    session_version = table.Column<Guid>(type: "uuid", nullable: false),
                    verification_hash = table.Column<string>(type: "text", nullable: true),
                    verification_expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    reset_hash = table.Column<string>(type: "text", nullable: true),
                    reset_expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.id);
                });

            migrationBuilder.Sql("""
                ALTER TABLE learnledger.users ENABLE ROW LEVEL SECURITY;
                REVOKE ALL ON learnledger.users FROM PUBLIC, anon, authenticated;
                GRANT SELECT, INSERT, UPDATE ON learnledger.users TO learnledger_api;
                CREATE POLICY api_only ON learnledger.users TO learnledger_api USING (true) WITH CHECK (true);
                """);

            migrationBuilder.CreateIndex(
                name: "IX_orders_owner_id_credential_id",
                schema: "learnledger",
                table: "orders",
                columns: new[] { "owner_id", "credential_id" });

            migrationBuilder.CreateIndex(
                name: "IX_orders_owner_id_customer_id",
                schema: "learnledger",
                table: "orders",
                columns: new[] { "owner_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "IX_orders_owner_id_received_date",
                schema: "learnledger",
                table: "orders",
                columns: new[] { "owner_id", "received_date" });

            migrationBuilder.CreateIndex(
                name: "IX_credentials_owner_id_customer_id",
                schema: "learnledger",
                table: "credentials",
                columns: new[] { "owner_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "IX_users_email",
                schema: "learnledger",
                table: "users",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_reset_hash",
                schema: "learnledger",
                table: "users",
                column: "reset_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_verification_hash",
                schema: "learnledger",
                table: "users",
                column: "verification_hash",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_credentials_customers_owner_id_customer_id",
                schema: "learnledger",
                table: "credentials",
                columns: new[] { "owner_id", "customer_id" },
                principalSchema: "learnledger",
                principalTable: "customers",
                principalColumns: new[] { "owner_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_credentials_users_owner_id",
                schema: "learnledger",
                table: "credentials",
                column: "owner_id",
                principalSchema: "learnledger",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_customers_users_owner_id",
                schema: "learnledger",
                table: "customers",
                column: "owner_id",
                principalSchema: "learnledger",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_orders_credentials_owner_id_credential_id",
                schema: "learnledger",
                table: "orders",
                columns: new[] { "owner_id", "credential_id" },
                principalSchema: "learnledger",
                principalTable: "credentials",
                principalColumns: new[] { "owner_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_orders_customers_owner_id_customer_id",
                schema: "learnledger",
                table: "orders",
                columns: new[] { "owner_id", "customer_id" },
                principalSchema: "learnledger",
                principalTable: "customers",
                principalColumns: new[] { "owner_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_orders_users_owner_id",
                schema: "learnledger",
                table: "orders",
                column: "owner_id",
                principalSchema: "learnledger",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_credentials_customers_owner_id_customer_id",
                schema: "learnledger",
                table: "credentials");

            migrationBuilder.DropForeignKey(
                name: "FK_credentials_users_owner_id",
                schema: "learnledger",
                table: "credentials");

            migrationBuilder.DropForeignKey(
                name: "FK_customers_users_owner_id",
                schema: "learnledger",
                table: "customers");

            migrationBuilder.DropForeignKey(
                name: "FK_orders_credentials_owner_id_credential_id",
                schema: "learnledger",
                table: "orders");

            migrationBuilder.DropForeignKey(
                name: "FK_orders_customers_owner_id_customer_id",
                schema: "learnledger",
                table: "orders");

            migrationBuilder.DropForeignKey(
                name: "FK_orders_users_owner_id",
                schema: "learnledger",
                table: "orders");

            migrationBuilder.DropTable(
                name: "users",
                schema: "learnledger");

            migrationBuilder.DropIndex(
                name: "IX_orders_owner_id_credential_id",
                schema: "learnledger",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "IX_orders_owner_id_customer_id",
                schema: "learnledger",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "IX_orders_owner_id_received_date",
                schema: "learnledger",
                table: "orders");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_customers_owner_id_id",
                schema: "learnledger",
                table: "customers");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_credentials_owner_id_id",
                schema: "learnledger",
                table: "credentials");

            migrationBuilder.DropIndex(
                name: "IX_credentials_owner_id_customer_id",
                schema: "learnledger",
                table: "credentials");

            migrationBuilder.DropColumn(
                name: "owner_id",
                schema: "learnledger",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "owner_id",
                schema: "learnledger",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "owner_id",
                schema: "learnledger",
                table: "credentials");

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

            migrationBuilder.CreateIndex(
                name: "IX_credentials_customer_id",
                schema: "learnledger",
                table: "credentials",
                column: "customer_id");

            migrationBuilder.AddForeignKey(
                name: "FK_credentials_customers_customer_id",
                schema: "learnledger",
                table: "credentials",
                column: "customer_id",
                principalSchema: "learnledger",
                principalTable: "customers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_orders_credentials_credential_id",
                schema: "learnledger",
                table: "orders",
                column: "credential_id",
                principalSchema: "learnledger",
                principalTable: "credentials",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_orders_customers_customer_id",
                schema: "learnledger",
                table: "orders",
                column: "customer_id",
                principalSchema: "learnledger",
                principalTable: "customers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
