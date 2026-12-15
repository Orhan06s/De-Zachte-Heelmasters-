using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace De_zachte_heelmeester.Migrations
{
    /// <inheritdoc />
    public partial class DOS01MedischDossier : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MedicalRecordEntries",
                columns: table => new
                {
                    MedicalRecordEntryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PatientBSN = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    AuthorUserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    AuthorName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AuthorRole = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicalRecordEntries", x => x.MedicalRecordEntryId);
                    table.ForeignKey(
                        name: "FK_MedicalRecordEntries_AspNetUsers_AuthorUserId",
                        column: x => x.AuthorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedicalRecordEntries_Patients_PatientBSN",
                        column: x => x.PatientBSN,
                        principalTable: "Patients",
                        principalColumn: "BSN",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MedicalRecordComments",
                columns: table => new
                {
                    MedicalRecordCommentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MedicalRecordEntryId = table.Column<int>(type: "int", nullable: false),
                    AuthorUserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    AuthorName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AuthorRole = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicalRecordComments", x => x.MedicalRecordCommentId);
                    table.ForeignKey(
                        name: "FK_MedicalRecordComments_AspNetUsers_AuthorUserId",
                        column: x => x.AuthorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedicalRecordComments_MedicalRecordEntries_MedicalRecordEntryId",
                        column: x => x.MedicalRecordEntryId,
                        principalTable: "MedicalRecordEntries",
                        principalColumn: "MedicalRecordEntryId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MedicalRecordAttachments",
                columns: table => new
                {
                    MedicalRecordAttachmentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MedicalRecordEntryId = table.Column<int>(type: "int", nullable: true),
                    MedicalRecordCommentId = table.Column<int>(type: "int", nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Data = table.Column<byte[]>(type: "varbinary(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicalRecordAttachments", x => x.MedicalRecordAttachmentId);
                    table.CheckConstraint("CK_MedicalRecordAttachments_Owner", "([MedicalRecordEntryId] IS NOT NULL AND [MedicalRecordCommentId] IS NULL)\r\nOR ([MedicalRecordEntryId] IS NULL AND [MedicalRecordCommentId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_MedicalRecordAttachments_MedicalRecordComments_MedicalRecordCommentId",
                        column: x => x.MedicalRecordCommentId,
                        principalTable: "MedicalRecordComments",
                        principalColumn: "MedicalRecordCommentId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedicalRecordAttachments_MedicalRecordEntries_MedicalRecordEntryId",
                        column: x => x.MedicalRecordEntryId,
                        principalTable: "MedicalRecordEntries",
                        principalColumn: "MedicalRecordEntryId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MedicalRecordAttachments_MedicalRecordCommentId",
                table: "MedicalRecordAttachments",
                column: "MedicalRecordCommentId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicalRecordAttachments_MedicalRecordEntryId",
                table: "MedicalRecordAttachments",
                column: "MedicalRecordEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicalRecordComments_AuthorUserId",
                table: "MedicalRecordComments",
                column: "AuthorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicalRecordComments_MedicalRecordEntryId",
                table: "MedicalRecordComments",
                column: "MedicalRecordEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicalRecordEntries_AuthorUserId",
                table: "MedicalRecordEntries",
                column: "AuthorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicalRecordEntries_PatientBSN",
                table: "MedicalRecordEntries",
                column: "PatientBSN");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MedicalRecordAttachments");

            migrationBuilder.DropTable(
                name: "MedicalRecordComments");

            migrationBuilder.DropTable(
                name: "MedicalRecordEntries");
        }
    }
}
