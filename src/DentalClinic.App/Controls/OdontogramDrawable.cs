using DentalClinic.Shared;

namespace DentalClinic.App.Controls;

/// <summary>
/// Draws the 32-tooth adult odontogram as two arches and supports hit-testing taps back
/// to FDI tooth numbers. Teeth are colored by their current condition; teeth without a
/// record are drawn as healthy.
/// </summary>
public class OdontogramDrawable : IDrawable
{
    private readonly Dictionary<int, RectF> _toothBounds = [];

    public IReadOnlyDictionary<int, ToothRecordDto> Records { get; set; } =
        new Dictionary<int, ToothRecordDto>();

    public int? SelectedTooth { get; set; }

    /// <summary>false = FDI (default), true = Universal 1-32 labels.</summary>
    public bool UseUniversalNumbers { get; set; }

    /// <summary>Returns the FDI number of the tooth at a tapped point, or null.</summary>
    public int? HitTest(Point p)
    {
        foreach (var (fdi, rect) in _toothBounds)
        {
            // generous hit area: include the number label zone around the tooth
            var expanded = new RectF(rect.X - 2, rect.Y - 2, rect.Width + 4, rect.Height + 4);
            if (expanded.Contains((float)p.X, (float)p.Y)) return fdi;
        }
        return null;
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        _toothBounds.Clear();
        canvas.Antialias = true;

        float w = dirtyRect.Width, h = dirtyRect.Height;
        const float sideMargin = 12f;
        const float midlineGap = 14f;              // extra gap between quadrants
        float cellW = (w - 2 * sideMargin - midlineGap) / 16f;
        float toothW = Math.Min(cellW * 0.78f, 46f);
        float toothH = Math.Min(toothW * 1.35f, h * 0.24f);
        float archAmplitude = Math.Min(h * 0.10f, 34f);
        const float labelSpace = 18f;

        canvas.FontSize = Math.Clamp(toothW * 0.42f, 9f, 13f);

        for (int i = 0; i < 16; i++)
        {
            float t = (i - 7.5f) / 7.5f;           // -1 .. 1 across the arch
            float archOffset = archAmplitude * t * t;
            float cx = sideMargin + cellW * (i + 0.5f) + (i >= 8 ? midlineGap : 0f);

            // Upper arch: incisors (center) highest, molars sweep down.
            int upperFdi = ToothNotation.UpperArchFdi[i];
            float upperY = 8f + archOffset;
            DrawTooth(canvas, upperFdi, new RectF(cx - toothW / 2, upperY, toothW, toothH), labelBelow: true);

            // Lower arch: mirrored, incisors lowest.
            int lowerFdi = ToothNotation.LowerArchFdi[i];
            float lowerY = h - 8f - toothH - archOffset;
            DrawTooth(canvas, lowerFdi, new RectF(cx - toothW / 2, lowerY, toothW, toothH), labelBelow: false);
        }

        // Midline hint
        canvas.StrokeColor = Color.FromArgb("#E9EBF3");
        canvas.StrokeSize = 1;
        canvas.StrokeDashPattern = [4, 4];
        float midX = sideMargin + cellW * 8 + midlineGap / 2;
        canvas.DrawLine(midX, 4, midX, h - 4);
        canvas.StrokeDashPattern = null;
    }

    private void DrawTooth(ICanvas canvas, int fdi, RectF rect, bool labelBelow)
    {
        _toothBounds[fdi] = rect;

        var record = Records.TryGetValue(fdi, out var r) ? r : null;
        var condition = record?.Condition ?? ToothCondition.Healthy;
        bool selected = SelectedTooth == fdi;

        float radius = rect.Width * 0.32f;

        if (selected)
        {
            canvas.FillColor = Color.FromArgb("#334E5BE6");
            canvas.FillRoundedRectangle(new RectF(rect.X - 4, rect.Y - 4, rect.Width + 8, rect.Height + 8), radius + 3);
        }

        canvas.FillColor = ConditionStyle.FillColor(condition);
        canvas.FillRoundedRectangle(rect, radius);

        canvas.StrokeSize = selected ? 2.5f : 1.2f;
        canvas.StrokeColor = selected ? Color.FromArgb("#4E5BE6") : Color.FromArgb("#CBD1DE");
        if (condition == ToothCondition.Missing) canvas.StrokeDashPattern = [3, 3];
        canvas.DrawRoundedRectangle(rect, radius);
        canvas.StrokeDashPattern = null;

        if (condition == ToothCondition.Missing)
        {
            // X across a missing tooth
            canvas.StrokeColor = Color.FromArgb("#CBD1DE");
            canvas.StrokeSize = 1.5f;
            float inset = rect.Width * 0.24f;
            canvas.DrawLine(rect.X + inset, rect.Y + inset, rect.Right - inset, rect.Bottom - inset);
            canvas.DrawLine(rect.Right - inset, rect.Y + inset, rect.X + inset, rect.Bottom - inset);
        }

        // Small badge when the tooth has history entries
        if (record is { HistoryCount: > 0 })
        {
            canvas.FillColor = Color.FromArgb("#4E5BE6");
            float br = 3.5f;
            canvas.FillCircle(rect.Right - br - 2, rect.Y + br + 2, br);
        }

        string label = UseUniversalNumbers
            ? ToothNotation.FdiToUniversal(fdi).ToString()
            : fdi.ToString();
        canvas.FontColor = Color.FromArgb("#5A6478");
        float labelY = labelBelow ? rect.Bottom + 2 : rect.Y - 16;
        canvas.DrawString(label, rect.X - 4, labelY, rect.Width + 8, 14,
            HorizontalAlignment.Center, VerticalAlignment.Center);
    }
}
