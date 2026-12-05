namespace DeZachteHeelmeestersTests.Appointments;

/// <summary>
/// A logged-in test specialist: the client with the login cookie and the EmployeeId of the specialist.
/// </summary>
public sealed record TestSpecialist(HttpClient Client, int EmployeeId) : IDisposable
{
    public void Dispose() => Client.Dispose();
}
