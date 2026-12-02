using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace AgriConnect.Hosting;

public sealed class Problem : Exception
{
    public int Status { get; }

    public Problem(int status, string message)
        : base(message)
    {
        Status = status;
    }

    public static Problem Missing(string what) => new(404, $"{what} not found.");

    public static Problem Conflict(string message) => new(409, message);
}

public static class Rules
{
    public static readonly string[] Districts = (
        "Ampara,Anuradhapura,Badulla,Batticaloa,Colombo,Galle,Gampaha,Hambantota,"
        + "Jaffna,Kalutara,Kandy,Kegalle,Kilinochchi,Kurunegala,Mannar,Matale,Matara,Monaragala,Mullaitivu,Nuwara Eliya,"
        + "Polonnaruwa,Puttalam,Ratnapura,Trincomalee,Vavuniya"
    ).Split(',');
    public static readonly string[] Units = ["kg", "bags", "litres", "units"];
    public static DateTime Today => DateTime.UtcNow.AddHours(5.5).Date;

    public static void Need(bool ok, string why)
    {
        if (!ok)
            throw new Problem(400, why);
    }

    public static string Text(string? value, int max, string label)
    {
        var s = value?.Trim() ?? "";
        Need(s.Length > 0 && s.Length <= max, $"{label} must be 1–{max} characters.");
        return s;
    }

    public static string District(string? v) =>
        Districts.FirstOrDefault(x =>
            string.Equals(x, v?.Trim(), StringComparison.OrdinalIgnoreCase)
        ) ?? throw new Problem(400, "Select a valid district.");

    public static string Unit(string? v) =>
        Units.Contains(v) ? v! : throw new Problem(400, "Select a valid unit.");

    public static void Quantity(int n) =>
        Need(n is >= 1 and <= 1000000, "Quantity must be 1 to 1,000,000 whole units.");

    public static void Price(decimal n) =>
        Need(
            n is >= 0 and <= 1000000 && decimal.Round(n, 2) == n,
            "Enter a positive price (up to LKR 1,000,000; at most two decimals)."
        );

    public static string Phone(string? v)
    {
        if (string.IsNullOrWhiteSpace(v))
            throw new Problem(400, "Enter a contact phone number.");

        // Remove formatting characters (spaces, dashes, parentheses, dots)
        var s = Regex.Replace(v.Trim(), @"[\s\-\(\)\.]", "");

        // Auto-normalize common entry patterns:
        // 94771234567 (11 digits without +) -> +94771234567
        if (Regex.IsMatch(s, @"^94\d{9}$"))
            s = "+" + s;
        // 771234567 (9 digits starting with non-zero) -> 0771234567
        else if (Regex.IsMatch(s, @"^[1-9]\d{8}$"))
            s = "0" + s;

        Need(
            Regex.IsMatch(s, @"^(?:0\d{9}|\+94\d{9}|\+?[0-9]{9,15})$"),
            "Use a valid phone number (e.g. 0771234567 or +94771234567)."
        );
        return s;
    }

    public static bool EqualSecret(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(a)),
            SHA256.HashData(Encoding.UTF8.GetBytes(b))
        );
}
