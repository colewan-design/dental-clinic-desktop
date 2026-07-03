namespace DentalClinic.Shared;

/// <summary>
/// Tooth numbering helpers. The database always stores FDI (ISO 3950) numbers;
/// Universal (US, 1-32) is a display-time conversion so either can be shown in the UI.
/// </summary>
public static class ToothNotation
{
    /// <summary>All 32 permanent teeth in FDI order, upper arch left-to-right as seen on a chart
    /// (patient's right first: 18..11, then 21..28), followed by the lower arch (48..41, 31..38).</summary>
    public static readonly int[] UpperArchFdi =
        [18, 17, 16, 15, 14, 13, 12, 11, 21, 22, 23, 24, 25, 26, 27, 28];

    public static readonly int[] LowerArchFdi =
        [48, 47, 46, 45, 44, 43, 42, 41, 31, 32, 33, 34, 35, 36, 37, 38];

    public static IEnumerable<int> AllFdi => UpperArchFdi.Concat(LowerArchFdi);

    public static bool IsValidFdi(int fdi)
    {
        int quadrant = fdi / 10, tooth = fdi % 10;
        return quadrant is >= 1 and <= 4 && tooth is >= 1 and <= 8;
    }

    /// <summary>FDI → Universal (1-32). Universal starts at the upper-right third molar (18 = 1),
    /// runs across the upper arch to 28 = 16, drops to the lower-left third molar (38 = 17),
    /// and runs across the lower arch to 48 = 32.</summary>
    public static int FdiToUniversal(int fdi)
    {
        int quadrant = fdi / 10, tooth = fdi % 10;
        return quadrant switch
        {
            1 => 9 - tooth,          // 18->1 ... 11->8
            2 => 8 + tooth,          // 21->9 ... 28->16
            3 => 25 - tooth,         // 38->17 ... 31->24
            4 => 24 + tooth,         // 41->25 ... 48->32
            _ => throw new ArgumentOutOfRangeException(nameof(fdi), fdi, "Not a valid FDI tooth number")
        };
    }

    public static string ToothName(int fdi)
    {
        string side = (fdi / 10) switch
        {
            1 => "Upper Right",
            2 => "Upper Left",
            3 => "Lower Left",
            4 => "Lower Right",
            _ => "?"
        };
        string type = (fdi % 10) switch
        {
            1 => "Central Incisor",
            2 => "Lateral Incisor",
            3 => "Canine",
            4 => "First Premolar",
            5 => "Second Premolar",
            6 => "First Molar",
            7 => "Second Molar",
            8 => "Third Molar",
            _ => "?"
        };
        return $"{side} {type}";
    }
}
