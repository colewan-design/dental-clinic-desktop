namespace DentalClinic.App.Controls;

/// <summary>Simple hand-drawn bar chart: category label + value per bar, auto-scaled Y axis.</summary>
public class BarChartDrawable : IDrawable
{
    public List<(string Label, decimal Value)> Data { get; set; } = [];
    public Color BarColor { get; set; } = Colors.Gray;
    public Color GridColor { get; set; } = Colors.LightGray;
    public Color TextColor { get; set; } = Colors.Gray;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.Antialias = true;
        if (Data.Count == 0) return;

        float w = dirtyRect.Width, h = dirtyRect.Height;
        const float leftAxis = 8f;
        const float bottomLabels = 22f;
        const float topPad = 16f;

        float chartH = h - bottomLabels - topPad;
        float chartW = w - leftAxis;
        decimal maxValue = Data.Max(d => d.Value);
        if (maxValue <= 0) maxValue = 1;

        // Gridlines (4 horizontal bands)
        canvas.StrokeColor = GridColor;
        canvas.StrokeSize = 1;
        for (int i = 0; i <= 4; i++)
        {
            float y = topPad + chartH * i / 4f;
            canvas.DrawLine(leftAxis, y, w, y);
        }

        float slot = chartW / Data.Count;
        float barWidth = Math.Min(slot * 0.55f, 44f);
        canvas.FontSize = 10;

        for (int i = 0; i < Data.Count; i++)
        {
            var (label, value) = Data[i];
            float barHeight = (float)(value / maxValue) * chartH;
            float cx = leftAxis + slot * (i + 0.5f);
            var barRect = new RectF(cx - barWidth / 2, topPad + chartH - barHeight, barWidth, barHeight);

            canvas.FillColor = BarColor;
            canvas.FillRoundedRectangle(barRect, 4);

            canvas.FontColor = TextColor;
            if (value > 0)
                canvas.DrawString(value.ToString("N0"), cx - slot / 2, barRect.Y - 14, slot, 12,
                    HorizontalAlignment.Center, VerticalAlignment.Center);

            canvas.DrawString(label, cx - slot / 2, topPad + chartH + 4, slot, bottomLabels - 4,
                HorizontalAlignment.Center, VerticalAlignment.Center);
        }
    }
}
