using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Practice3.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ImportRunRolesSaved : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "roles_saved",
                table: "import_runs",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "roles_saved",
                table: "import_runs");
        }
    }
}
