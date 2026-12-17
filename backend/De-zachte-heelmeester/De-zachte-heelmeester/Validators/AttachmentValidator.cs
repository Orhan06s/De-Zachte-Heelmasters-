using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Validators;

public static class AttachmentValidator
{
    public const long MaxFileSize = 5 * 1024 * 1024;
    public const int MaxAttachments = 5;

    public const string FileTypeMessage = "Je kunt alleen een foto (JPG of PNG) of een PDF toevoegen.";
    public const string TooLargeMessage = "Een bijlage mag maximaal 5 MB zijn.";
    public const string TooManyMessage = "Je kunt maximaal 5 bijlagen toevoegen.";
    
    private static readonly string[] AllowedContentTypes = ["image/jpeg", "image/png", "application/pdf"];

    public static List<string> Validate(List<AttachmentInfo> attachments)
    {
        var errors = new List<string>();

        if (attachments.Count > MaxAttachments)
        {
            errors.Add(TooManyMessage);
        }

        if (attachments.Any(a => !AllowedContentTypes.Contains(a.ContentType)))
        {
            errors.Add(FileTypeMessage);
        }

        if (attachments.Any(a => a.Size > MaxFileSize))
        {
            errors.Add(TooLargeMessage);
        }

        return errors;
    }
}