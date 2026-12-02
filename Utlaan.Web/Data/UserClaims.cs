namespace Utlaan.Web.Data;

// Custom claim types stored on users
public static class UserClaims
{
    public const string FullName = "FullName";

    // UTC timestamp for when the user accepted the privacy policy
    public const string PrivacyAcceptedAt = "PrivacyAcceptedAt";

    // UTC timestamp for when an admin approved the user
    public const string ApprovedAt = "ApprovedAt";
}
