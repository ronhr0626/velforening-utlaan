namespace Utlaan.Web.Data;

// Admin-controlled settings for how long personal data on loans is kept (single row)
public class RetentionSettings
{
    public int Id { get; set; }

    // When true, old loans are anonymized automatically once a day
    public bool AutoAnonymize { get; set; }

    // Returned loans older than this are anonymized
    public int RetentionMonths { get; set; } = 12;

    public DateTime? LastRunAt { get; set; }
    public int LastRunCount { get; set; }
}
