using System.ComponentModel.DataAnnotations;

namespace gestion_de_document.Models;

public enum RequestStatus
{
    Pending,
    Approved,
    Rejected
}

public class DocumentRequest
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int DocumentTypeId { get; set; }
    public DocumentType DocumentType { get; set; } = null!;

    public RequestStatus Status { get; set; } = RequestStatus.Pending;

    public DateTime DateRequest { get; set; } = DateTime.Now;
    public DateTime? DateValidation { get; set; }

    public string? GeneratedFilePath { get; set; }
    public string? RejectionReason { get; set; }
    public string? VerificationCode { get; set; }
}
