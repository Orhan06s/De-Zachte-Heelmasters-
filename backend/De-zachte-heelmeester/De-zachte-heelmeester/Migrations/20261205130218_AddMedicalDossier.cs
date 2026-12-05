using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace De_zachte_heelmeester.Migrations
{
    /// <inheritdoc />
    public partial class AddMedicalDossier : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DossierEvents",
                columns: table => new
                {
                    EventId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PatientBSN = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    AuthorName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AuthorRole = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DossierEvents", x => x.EventId);
                    table.ForeignKey(
                        name: "FK_DossierEvents_Patients_PatientBSN",
                        column: x => x.PatientBSN,
                        principalTable: "Patients",
                        principalColumn: "BSN",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DossierAttachments",
                columns: table => new
                {
                    AttachmentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EventId = table.Column<int>(type: "int", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Data = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    DossierEventEventId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DossierAttachments", x => x.AttachmentId);
                    table.ForeignKey(
                        name: "FK_DossierAttachments_DossierEvents_DossierEventEventId",
                        column: x => x.DossierEventEventId,
                        principalTable: "DossierEvents",
                        principalColumn: "EventId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DossierComments",
                columns: table => new
                {
                    CommentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EventId = table.Column<int>(type: "int", nullable: false),
                    AuthorName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AuthorRole = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DossierEventEventId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DossierComments", x => x.CommentId);
                    table.ForeignKey(
                        name: "FK_DossierComments_DossierEvents_DossierEventEventId",
                        column: x => x.DossierEventEventId,
                        principalTable: "DossierEvents",
                        principalColumn: "EventId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DossierAttachments_DossierEventEventId",
                table: "DossierAttachments",
                column: "DossierEventEventId");

            migrationBuilder.CreateIndex(
                name: "IX_DossierComments_DossierEventEventId",
                table: "DossierComments",
                column: "DossierEventEventId");

            migrationBuilder.CreateIndex(
                name: "IX_DossierEvents_PatientBSN",
                table: "DossierEvents",
                column: "PatientBSN");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DossierAttachments");

            migrationBuilder.DropTable(
                name: "DossierComments");

            migrationBuilder.DropTable(
                name: "DossierEvents");
        }
    }
}
