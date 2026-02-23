using System.ComponentModel.DataAnnotations;

namespace gestion_de_document.Models;

public class DocumentType
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public UserRole ForRole { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<DocumentRequest> DocumentRequests { get; set; } = new List<DocumentRequest>();
}
