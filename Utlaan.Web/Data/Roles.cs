namespace Utlaan.Web.Data;

// Role names used across the app
public static class Roles
{
    public const string User = "User";
    public const string Admin = "Admin";

    // Has Admin rights plus the right to give/remove the Admin role
    public const string SuperAdmin = "SuperAdmin";
}
