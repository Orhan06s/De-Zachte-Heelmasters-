using Microsoft.AspNetCore.Http;

namespace De_zachte_heelmeester.Models;

public class CreateReferralForm
{
    public string PatientBsn { get; set; } = string.Empty;
    public string CareCode { get; set; } = string.Empty;
    public string? Explanation { get; set; }
    public List<IFormFile> Attachments { get; set; } = [];
}