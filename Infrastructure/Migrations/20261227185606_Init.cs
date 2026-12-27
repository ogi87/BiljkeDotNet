using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Biljke",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Naziv = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Vrsta = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Lokacija = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IntervalZalivanjaDana = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Biljke", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Zalivanja",
                columns: table => new
                {
                    BrojZalivanja = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DatumVreme = table.Column<DateTime>(type: "datetime2", nullable: false),
                    KolicinaMl = table.Column<int>(type: "int", nullable: false),
                    BiljkaId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Zalivanja", x => x.BrojZalivanja);
                    table.ForeignKey(
                        name: "FK_Zalivanja_Biljke_BiljkaId",
                        column: x => x.BiljkaId,
                        principalTable: "Biljke",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Biljke",
                columns: new[] { "Id", "IntervalZalivanjaDana", "Lokacija", "Naziv", "Vrsta" },
                values: new object[,]
                {
                    { 1, 7, "Dnevna soba", "Monstera", "Tropska" },
                    { 2, 5, "Spavaca soba", "Fikus", "Sobna" },
                    { 3, 2, "Kuhinja", "Bosiljak", "Zacinska" },
                    { 4, 14, "Terasa", "Kaktus", "Sukulent" }
                });

            migrationBuilder.InsertData(
                table: "Zalivanja",
                columns: new[] { "BrojZalivanja", "BiljkaId", "DatumVreme", "KolicinaMl" },
                values: new object[,]
                {
                    { 100, 1, new DateTime(2026, 12, 8, 9, 0, 0, 0, DateTimeKind.Unspecified), 400 },
                    { 101, 1, new DateTime(2026, 12, 15, 9, 30, 0, 0, DateTimeKind.Unspecified), 450 },
                    { 102, 2, new DateTime(2026, 12, 26, 10, 0, 0, 0, DateTimeKind.Unspecified), 300 },
                    { 103, 3, new DateTime(2026, 12, 24, 8, 0, 0, 0, DateTimeKind.Unspecified), 150 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Zalivanja_BiljkaId",
                table: "Zalivanja",
                column: "BiljkaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Zalivanja");

            migrationBuilder.DropTable(
                name: "Biljke");
        }
    }
}
