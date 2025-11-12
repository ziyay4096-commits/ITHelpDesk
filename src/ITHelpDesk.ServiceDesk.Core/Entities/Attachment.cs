using System;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class Attachment
{
    public long AttachmentId { get; set; }
    public long TicketId { get; set; }
    public string FileName { get; set; } = null!;
    public string? ContentType { get; set; }
    public long FileSizeBytes { get; set; }
    public string StoragePath { get; set; } = null!;
    public int? UploadedByUserId { get; set; }
    public DateTime UploadedUtc { get; set; }

    public Ticket Ticket { get; set; } = null!;
    public User? UploadedBy { get; set; }
}

