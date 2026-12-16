namespace AirPlay;

public class Refused(string reason) : Exception(reason);
public static class Rules
{
    public static void Require(bool ok, string message = "Permission denied.") { if (!ok) throw new Refused(message); }
    public const string StudentDomain = "students.au.edu.pk";
    public static bool Allowed(string? email, bool verified, string? hd = null)
    {
        if (!verified || string.IsNullOrEmpty(email) || !System.Text.Ascii.IsValid(email)) return false;
        int at = email.IndexOf('@');
        return at is > 0 and <= 64
            && email[(at + 1)..].Equals(StudentDomain, StringComparison.OrdinalIgnoreCase)
            && (hd == null || (System.Text.Ascii.IsValid(hd) && hd.Equals(StudentDomain, StringComparison.OrdinalIgnoreCase)))
            && System.Text.RegularExpressions.Regex.IsMatch(email[..at], @"\A[a-zA-Z0-9_+-]+(?:\.[a-zA-Z0-9_+-]+)*\z");
    }
    public static DateTime Local(DateTime utc) => DateTime.SpecifyKind(utc.AddHours(5), DateTimeKind.Unspecified);
    public static DateTime Utc(DateTime local) => DateTime.SpecifyKind(local.AddHours(-5), DateTimeKind.Utc);
    public static bool Active(this Booking b) => b.Status is "Confirmed" or "Pending";
    public static string BookingMessage(this Player p) => p.BookingUntil is DateTime end
        ? $"Bookings paused until {Local(end):dd MMM yyyy HH:mm} PKT. {p.BookingReason}" : "";
    public static bool Suspended(this Player p) => p.Until > DateTime.UtcNow;
    public static bool Overlap(DateTime a, DateTime b, DateTime c, DateTime d) => a < d && b > c;
}


