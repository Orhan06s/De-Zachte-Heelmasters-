using Microsoft.EntityFrameworkCore.Migrations;

namespace De_zachte_heelmeester.Migrations;

public partial class TOE01PatientAccess : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PatientAccesses",
            columns: table => new
            {
                PatientBSN = table.Column<string>(type: "nvarchar(9)", nullable: false),
                EmployeeId = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PatientAccesses", x => new { x.PatientBSN, x.EmployeeId });
                table.ForeignKey("FK_PatientAccesses_Patients_PatientBSN", x => x.PatientBSN, "Patients", "BSN", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_PatientAccesses_Employees_EmployeeId", x => x.EmployeeId, "Employees", "EmployeeId", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex("IX_PatientAccesses_EmployeeId", "PatientAccesses", "EmployeeId");
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("PatientAccesses");
}
