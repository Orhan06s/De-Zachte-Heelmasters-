using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Services;

/// <summary>
/// The result of opening an attachment. Attachment is only filled when Status is Found. 
/// </summary>
public record AttachmentResult(AttachmentStatus Status, MedicalRecordAttachment? Attachment);
