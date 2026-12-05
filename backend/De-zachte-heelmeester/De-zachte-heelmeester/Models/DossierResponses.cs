namespace De_zachte_heelmeester.Models;

/// <summary>
/// Metadata of an attachment shown on the timeline. The file bytes are loaded through a separate endpoint.
/// </summary>
public record DossierAttachmentResponse(int AttachmentId, string FileName, string ContentType);

/// <summary>
/// One comment on a dossier event.
/// </summary>
public record DossierCommentResponse(int CommentId, string AuthorName, string AuthorRole, string Content, DateTime CreatedAt);

/// <summary>
/// One event on the patient's medical dossier timeline, including attachments and comments.
/// </summary>
public record DossierEventResponse(
    int EventId,
    string AuthorName,
    string AuthorRole,
    string Content,
    DateTime CreatedAt,
    List<DossierAttachmentResponse> Attachments,
    List<DossierCommentResponse> Comments);