using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Utlaan.Web.Pages.Admin;

// Admin dashboard; access is restricted by the AdminOnly policy in Program.cs
public class IndexModel : PageModel
{
    public void OnGet()
    {
    }
}
