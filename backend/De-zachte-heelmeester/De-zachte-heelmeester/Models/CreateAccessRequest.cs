namespace De_zachte_heelmeester.Models;

/// <summary>
/// The specialist asks access to the medical record of this patient. Who asks comes from the login, not from here.
/// </summary>
public class CreateAccessRequest
{
    public string PatientBsn { get; set; } = string.Empty;
}
