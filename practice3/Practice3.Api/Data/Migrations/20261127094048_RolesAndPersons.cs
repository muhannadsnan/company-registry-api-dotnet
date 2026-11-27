using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Practice3.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class RolesAndPersons : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "persons",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    birth_date = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_persons", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    orgnr = table.Column<string>(type: "character(9)", fixedLength: true, maxLength: 9, nullable: false),
                    role_type = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    resigned = table.Column<bool>(type: "boolean", nullable: false),
                    person_id = table.Column<long>(type: "bigint", nullable: true),
                    unit_orgnr = table.Column<string>(type: "character(9)", fixedLength: true, maxLength: 9, nullable: true),
                    unit_name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_roles", x => x.id);
                    table.CheckConstraint("ck_roles_person_or_unit", "(person_id IS NULL) <> (unit_orgnr IS NULL)");
                    table.ForeignKey(
                        name: "fk_roles_companies_orgnr",
                        column: x => x.orgnr,
                        principalTable: "companies",
                        principalColumn: "orgnr",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_roles_persons_person_id",
                        column: x => x.person_id,
                        principalTable: "persons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_persons_name_birth_date",
                table: "persons",
                columns: new[] { "name", "birth_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_roles_orgnr",
                table: "roles",
                column: "orgnr");

            migrationBuilder.CreateIndex(
                name: "ix_roles_person_id",
                table: "roles",
                column: "person_id");

            migrationBuilder.CreateIndex(
                name: "ix_roles_role_type",
                table: "roles",
                column: "role_type");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "roles");

            migrationBuilder.DropTable(
                name: "persons");
        }
    }
}
