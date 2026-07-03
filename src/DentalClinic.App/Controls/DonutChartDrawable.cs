namespace DentalClinic.App.Controls;

/// <summary>Simple hand-drawn donut chart. Legend is rendered separately in XAML, not here.</summary>
public class DonutChartDrawable : IDrawable
{
    public List<(string Label, double Value, Color Color)> Segments { get; set; } = [];
    public Color HoleColor { get; set; } = Colors.White;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.Antialias = true;
        var segments = Segments.Where(s => s.Value > 0).ToList();
        if (segments.Count == 0) return;

        double total = segments.Sum(s => s.Value);
        float size = Math.Min(dirtyRect.Width, dirtyRect.Height);
        float cx = dirtyRect.Width / 2f, cy = dirtyRect.Height / 2f;
        float outerRadius = size / 2f - 4f;
        float innerRadius = outerRadius * 0.58f;

        float startAngle = -90f;
        foreach (var (_, value, color) in segments)
        {
            float sweep = (float)(value / total * 360.0);
            var rect = new RectF(cx - outerRadius, cy - outerRadius, outerRadius * 2, outerRadius * 2);

            canvas.FillColor = color;
            var path = new PathF();
            path.MoveTo(cx, cy);
            path.LineTo(
                cx + outerRadius * (float)Math.Cos(startAngle * Math.PI / 180),
                cy + outerRadius * (float)Math.Sin(startAngle * Math.PI / 180));
            path.AddArc(rect.X, rect.Y, rect.Right, rect.Bottom, startAngle, startAngle + sweep, true);
            path.Close();
            canvas.FillPath(path);

            startAngle += sweep;
        }

        // Punch the donut hole using the card's background color.
        canvas.FillColor = HoleColor;
        canvas.FillEllipse(cx - innerRadius, cy - innerRadius, innerRadius * 2, innerRadius * 2);
    }
}
