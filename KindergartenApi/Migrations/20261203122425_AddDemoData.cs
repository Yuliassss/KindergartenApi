using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KindergartenApi.Migrations
{
    /// <inheritdoc />
    public partial class AddDemoData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Groups",
                columns: new[] { "Id", "Name", "MinAge", "MaxAge", "Capacity" },
                values: new object[,] { { 1, "Солнышко", 3, 5, 12 }, { 2, "Радуга", 5, 7, 15 } });

            migrationBuilder.Sql("""
                INSERT INTO "Children" ("Id", "Name", "BirthDate", "GroupId") VALUES
                    (1, 'Аня', date('now', 'localtime', '-4 years'), 1),
                    (2, 'Миша', date('now', 'localtime', '-6 years'), 2)
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData("Children", "Id", 1);
            migrationBuilder.DeleteData("Children", "Id", 2);
            migrationBuilder.DeleteData("Groups", "Id", 1);
            migrationBuilder.DeleteData("Groups", "Id", 2);
        }
    }
}
