using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class EmailOtp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "otp_failures",
                schema: "learnledger",
                table: "users",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "otp_fourth_sent",
                schema: "learnledger",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "otp_last_sent",
                schema: "learnledger",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "otp_locked_until",
                schema: "learnledger",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "otp_previous_sent",
                schema: "learnledger",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "otp_third_sent",
                schema: "learnledger",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "otp_version",
                schema: "learnledger",
                table: "users",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "otp_failures",
                schema: "learnledger",
                table: "users");

            migrationBuilder.DropColumn(
                name: "otp_fourth_sent",
                schema: "learnledger",
                table: "users");

            migrationBuilder.DropColumn(
                name: "otp_last_sent",
                schema: "learnledger",
                table: "users");

            migrationBuilder.DropColumn(
                name: "otp_locked_until",
                schema: "learnledger",
                table: "users");

            migrationBuilder.DropColumn(
                name: "otp_previous_sent",
                schema: "learnledger",
                table: "users");

            migrationBuilder.DropColumn(
                name: "otp_third_sent",
                schema: "learnledger",
                table: "users");

            migrationBuilder.DropColumn(
                name: "otp_version",
                schema: "learnledger",
                table: "users");
        }
    }
}
