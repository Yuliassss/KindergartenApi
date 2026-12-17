using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace KindergartenApi.Migrations
{
    /// <inheritdoc />
    public partial class AddUsers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Username = table.Column<string>(type: "TEXT", nullable: false),
                    Role = table.Column<string>(type: "TEXT", nullable: false),
                    PasswordHash = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Username);
                });

            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "Username", "PasswordHash", "Role" },
                values: new object[,]
                {
                    { "admin", "AQAAAAIAAYagAAAAEIrCN3rvrgPh9YARox9IKv9YR22cHyrPMjRO55YdfkuGmodBVQd0crZ0772rwQ42Mw==", "Admin" },
                    { "reader", "AQAAAAIAAYagAAAAENEQWG70lwiRcLwgbwOIhyZC9reDH6iiEv4exunBJ7B7gGsVQnKsEaSk06DbgKzM3A==", "Reader" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
