using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Services;

/// <summary>
/// The medical record of the logged-in patient. PatientFound is false when the user has the role Patient
/// but no patient details, then Entries is empty and the controller returns 404 with a message.
/// </summary>
public record MedicalRecordResult(bool PatientFound, List<MedicalRecordEntryResponse> Entries);
