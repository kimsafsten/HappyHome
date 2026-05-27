using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HappyHome.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDiagnosForslagEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DiagnosForslag",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KonsultationId = table.Column<int>(type: "int", nullable: false),
                    Diagnos = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Sannolikhet = table.Column<int>(type: "int", nullable: false),
                    Motivering = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Rekommendation = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Skapad = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiagnosForslag", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DiagnosForslag_Konsultationer_KonsultationId",
                        column: x => x.KonsultationId,
                        principalTable: "Konsultationer",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DiagnosForslag_KonsultationId",
                table: "DiagnosForslag",
                column: "KonsultationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DiagnosForslag");
        }
    }
}
