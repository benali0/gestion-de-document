using System.ComponentModel.DataAnnotations;

namespace gestion_de_document.Models;

public class AcademicYear
{
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string Label { get; set; } = string.Empty;

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    public bool IsCurrent { get; set; }
}
