namespace De_zachte_heelmeester.Models;

public class CreateReferralRequest
{
    public string PatientBsn { get; set; } = string.Empty;
    public string CareCode { get; set; } = string.Empty;
    public string? Explanation { get; set; }
    public List<AttachmentUpload> Attachments { get; set; } = [];
}

public record AttachmentUpload(string FileName, string ContentType, byte[] Data);