using Microsoft.AspNetCore.Mvc.RazorPages;
using Utlaan.Web.Data;

namespace Utlaan.Web.Pages.Admin;

// Admin dashboard; access is restricted by the AdminOnly policy in Program.cs
public class IndexModel(RetentionService retention) : PageModel
{
    public int DueCount { get; private set; }
    public bool AutoAnonymize { get; private set; }

    public async Task OnGetAsync()
    {
        var settings = await retention.GetSettingsAsync();
        AutoAnonymize = settings.AutoAnonymize;
        DueCount = await retention.CountDueAsync();
    }
}
