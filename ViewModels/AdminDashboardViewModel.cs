using gestion_de_document.Models;

namespace gestion_de_document.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalUsers { get; set; }
    public int StudentCount { get; set; }
    public int TeacherCount { get; set; }
    public int TotalRequests { get; set; }
    public int PendingRequests { get; set; }
    public int ApprovedRequests { get; set; }
    public int RejectedRequests { get; set; }
    public List<DocumentRequest> RecentPending { get; set; } = new();
}
