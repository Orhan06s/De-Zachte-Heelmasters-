using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;
using De_zachte_heelmeester.Services;
using Moq;

namespace DeZachteHeelmeestersTests.Appointments;

/// <summary>
/// AFS-05 AC1: the name of the patient in the agendas of the employee.
/// A patient who registered himself has no name, only a BSN and an e-mail address.
/// </summary>
[TestClass]
public class PlanningServiceAgendasTest
{
    private static readonly DateOnly Date = new(2027, 6, 14);

    [TestMethod]
    [TestProperty("AFS-05", "AC1")]
    public async Task TC_AFS_31_Agendas_PatientWithoutName_ShowsBsn()
    {
        // Arrange: a patient without a first and last name
        var service = ServiceWith(AppointmentOf(new Patient { BSN = "111222333" }));

        // Act
        var agendas = await service.GetAgendasAsync(Date);

        // Assert: the employee sees the BSN, so he still knows who the patient is
        Assert.AreEqual("111222333", agendas.Single().PatientName);
    }

    [TestMethod]
    [TestProperty("AFS-05", "AC1")]
    public async Task TC_AFS_31_Agendas_PatientWithName_ShowsName()
    {
        // Arrange: a patient with a name
        var service = ServiceWith(AppointmentOf(new Patient { BSN = "111222333", FirstName = "Jan", LastName = "Jansen" }));

        // Act
        var agendas = await service.GetAgendasAsync(Date);

        // Assert: the name is shown, not the BSN
        Assert.AreEqual("Jan Jansen", agendas.Single().PatientName);
    }

    private static PlanningService ServiceWith(Appointment appointment)
    {
        var appointmentRepository = new Mock<IAppointmentRepository>();
        appointmentRepository.Setup(r => r.GetAgendasAsync(Date)).ReturnsAsync(new List<Appointment> { appointment });

        return new PlanningService(new Mock<IEmployeeRepository>().Object, appointmentRepository.Object);
    }

    private static Appointment AppointmentOf(Patient patient) => new()
    {
        AppointmentId = 1,
        PatientBSN = patient.BSN,
        Patient = patient,
        TimeSlot = new TimeSlot
        {
            EmployeeId = 2,
            Date = Date.ToDateTime(TimeOnly.MinValue),
            StartTime = new TimeSpan(10, 0, 0),
            EndTime = new TimeSpan(10, 45, 0),
            Employee = new Employee { EmployeeId = 2, Name = "Test Cardioloog" }
        },
        Referral = new Referral { CareCode = "Z0001" }
    };
}
