using gestion_de_document.Models;

namespace gestion_de_document.ViewModels;

public class DashboardViewModel
{
    public User? CurrentUser { get; set; }
    public List<DocumentRequest> RecentRequests { get; set; } = new();
    public int TotalRequests { get; set; }
    public int PendingRequests { get; set; }
    public int ApprovedRequests { get; set; }
    public int RejectedRequests { get; set; }
}
