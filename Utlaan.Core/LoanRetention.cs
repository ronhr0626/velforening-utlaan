using Utlaan.Core.Models;

namespace Utlaan.Core;

// Rules for removing personal data from old loans (GDPR storage limitation)
public static class LoanRetention
{
    // Shown instead of the borrower's name after anonymization
    public const string AnonymizedName = "Tidligere lån";

    // Shown on loans that belonged to a deleted member
    public const string FormerMemberName = "Tidligere medlem";

    // Replaces the user id so the loan can no longer be linked to a person
    public const string AnonymizedUserId = "anonymized";

    // Loans returned on or before this time are due for anonymization
    public static DateTime Cutoff(DateTime nowUtc, int months) => nowUtc.AddMonths(-months);

    // A loan is due when it was returned long enough ago and still has personal data
    public static bool IsDue(Loan loan, DateTime nowUtc, int months)
        => loan.ReturnedAt is DateTime returned
           && returned <= Cutoff(nowUtc, months)
           && loan.UserId != AnonymizedUserId;

    // Removes the name and the link to the user; the loan itself stays as statistics
    public static void Anonymize(Loan loan, string replacementName = AnonymizedName)
    {
        loan.BorrowerName = replacementName;
        loan.UserId = AnonymizedUserId;
    }
}
