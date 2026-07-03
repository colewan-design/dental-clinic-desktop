using DentalClinic.Shared;

namespace DentalClinic.App.Controls;

/// <summary>Display colors/labels for tooth conditions, shared by the odontogram and its legend.</summary>
public static class ConditionStyle
{
    public static Color FillColor(ToothCondition c) => c switch
    {
        ToothCondition.Healthy => Colors.White,
        ToothCondition.Decayed => Color.FromArgb("#FFE6BF"),
        ToothCondition.Filled => Color.FromArgb("#DDE4FF"),
        ToothCondition.Crowned => Color.FromArgb("#FFE8AE"),
        ToothCondition.RootCanal => Color.FromArgb("#E4D9FF"),
        ToothCondition.Missing => Color.FromArgb("#EEF0F5"),
        ToothCondition.NeedsExtraction => Color.FromArgb("#FFD9D6"),
        ToothCondition.Implant => Color.FromArgb("#D4F5EF"),
        ToothCondition.Bridge => Color.FromArgb("#E5D5C7"),
        _ => Colors.White
    };

    public static Color AccentColor(ToothCondition c) => c switch
    {
        ToothCondition.Healthy => Color.FromArgb("#D2D7E5"),
        ToothCondition.Decayed => Color.FromArgb("#F79009"),
        ToothCondition.Filled => Color.FromArgb("#7B86F0"),
        ToothCondition.Crowned => Color.FromArgb("#E5B51A"),
        ToothCondition.RootCanal => Color.FromArgb("#8B6AE6"),
        ToothCondition.Missing => Color.FromArgb("#BCC4D8"),
        ToothCondition.NeedsExtraction => Color.FromArgb("#E05A4F"),
        ToothCondition.Implant => Color.FromArgb("#18A89B"),
        ToothCondition.Bridge => Color.FromArgb("#A0785C"),
        _ => Color.FromArgb("#D2D7E5")
    };

    public static string Label(ToothCondition c) => c switch
    {
        ToothCondition.NeedsExtraction => "Needs extraction",
        ToothCondition.RootCanal => "Root canal",
        _ => c.ToString()
    };

    public static IEnumerable<ToothCondition> All => Enum.GetValues<ToothCondition>();
}
