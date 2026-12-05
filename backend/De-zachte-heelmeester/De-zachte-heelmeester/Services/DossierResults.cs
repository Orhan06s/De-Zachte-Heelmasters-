using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Services;

/// <summary>
/// Outcome of a dossier or attachment request. The controller turns it into a status code and a message.
/// </summary>
public enum DossierAccessStatus
{
    Allowed,
    Forbidden,
    PatientNotFound,
    NotFound
}

public record DossierTimelineResult(DossierAccessStatus Status, List<DossierEventResponse> Events);

public record DossierAttachmentResult(DossierAccessStatus Status, string? FileName, string? ContentType, byte[]? Data);