using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Services;

public interface IAppointmentChangeService
{
    Task<List<MyAppointmentResponse>> GetMyAppointmentsAsync(string userId);
    Task<AppointmentChangeResult> CancelAsync(string userId, int appointmentId);
    Task<AppointmentChangeResult> RescheduleAsync(string userId, int appointmentId, RescheduleAppointmentRequest request);
    Task<AppointmentChangeResult> RescheduleByEmployeeAsync(int appointmentId, RescheduleAppointmentRequest request);
}