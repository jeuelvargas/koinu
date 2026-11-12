using System.Globalization;

namespace Koinu.Services;

/// <summary>Formatting helpers so every amount looks the same: ₱1,500.00</summary>
public static class Fmt
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>₱320.00 or -₱100.00</summary>
    public static string Peso(decimal value) =>
        (value < 0 ? "-₱" : "₱") + Math.Abs(value).ToString("N2", Inv);

    /// <summary>+₱100.00 or -₱85.00</summary>
    public static string Signed(decimal value, bool positive) =>
        (positive ? "+₱" : "-₱") + Math.Abs(value).ToString("N2", Inv);

    /// <summary>₱1,500 (no decimals when not needed)</summary>
    public static string Short(decimal value) =>
        "₱" + value.ToString("#,0.##", Inv);
}
