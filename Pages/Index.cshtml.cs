using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace gestion_de_document.Pages;

public class IndexModel : PageModel
{
    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToPage("/Account/Login");

        var role = User.FindFirst(ClaimTypes.Role)?.Value;
        return role == "Admin" ? RedirectToPage("/Admin/Dashboard") : RedirectToPage("/Dashboard");
    }
}
