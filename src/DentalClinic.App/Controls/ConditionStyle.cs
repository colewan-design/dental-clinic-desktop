using DentalClinic.Shared;

namespace DentalClinic.App.Controls;

/// <summary>Display colors/labels for tooth conditions, shared by the odontogram and its legend.</summary>
public static class ConditionStyle
{
    public static Color FillColor(ToothCondition c) => c switch
    {
        ToothCondition.Healthy => Colors.White,
        ToothCondition.Decayed => Color.FromArgb("#F79009"),
        ToothCondition.Filled => Color.FromArgb("#7B86F0"),
        ToothCondition.Crowned => Color.FromArgb("#F5B917"),
        ToothCondition.RootCanal => Color.FromArgb("#9B5DE5"),
        ToothCondition.Missing => Color.FromArgb("#EEF0F5"),
        ToothCondition.NeedsExtraction => Color.FromArgb("#F04438"),
        ToothCondition.Implant => Color.FromArgb("#14B8A6"),
        ToothCondition.Bridge => Color.FromArgb("#A0785C"),
        _ => Colors.White
    };

    public static string Label(ToothCondition c) => c switch
    {
        ToothCondition.NeedsExtraction => "Needs extraction",
        ToothCondition.RootCanal => "Root canal",
        _ => c.ToString()
    };

    public static IEnumerable<ToothCondition> All => Enum.GetValues<ToothCondition>();
}
