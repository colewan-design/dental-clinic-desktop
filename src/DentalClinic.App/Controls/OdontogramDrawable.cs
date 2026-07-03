using DentalClinic.Shared;

namespace DentalClinic.App.Controls;

/// <summary>
/// Draws interactive labels and condition overlays on top of the authored odontogram asset.
/// </summary>
public class OdontogramDrawable : IDrawable
{
    private const float AssetWidth = 1663f;
    private const float AssetHeight = 945f;
    private static readonly RectF AssetContentBounds = new(47f, 36f, 1594f, 865f);

    private readonly Dictionary<int, RectF> _hitBounds = [];

    public IReadOnlyDictionary<int, ToothRecordDto> Records { get; set; } =
        new Dictionary<int, ToothRecordDto>();

    public int? SelectedTooth { get; set; }

    /// <summary>false = FDI (default), true = Universal 1-32 labels.</summary>
    public bool UseUniversalNumbers { get; set; }

    /// <summary>Returns the FDI number of the tooth at a tapped point, or null.</summary>
    public int? HitTest(Point p)
    {
        foreach (var (fdi, rect) in _hitBounds)
        {
            var expanded = new RectF(rect.X - 4, rect.Y - 4, rect.Width + 8, rect.Height + 8);
            if (expanded.Contains((float)p.X, (float)p.Y))
                return fdi;
        }

        return null;
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        _hitBounds.Clear();
        canvas.Antialias = true;

        var imageRect = GetAspectFitRect(dirtyRect, AssetWidth, AssetHeight);
        var artRect = GetContentRect(imageRect);

        float slotW = artRect.Width / 16f;

        float upperFrontTop = artRect.Y + artRect.Height * 0.00f;
        float upperFrontHeight = artRect.Height * 0.315f;
        float upperLabelY = artRect.Y + artRect.Height * 0.345f;
        float upperOcclusalTop = artRect.Y + artRect.Height * 0.365f;
        float upperOcclusalHeight = artRect.Height * 0.125f;

        float lowerOcclusalTop = artRect.Y + artRect.Height * 0.535f;
        float lowerOcclusalHeight = artRect.Height * 0.120f;
        float lowerLabelY = artRect.Y + artRect.Height * 0.680f;
        float lowerFrontTop = artRect.Y + artRect.Height * 0.700f;
        float lowerFrontHeight = artRect.Height * 0.300f;

        var upperGumAnchors = new List<PointF>(16);
        var lowerGumAnchors = new List<PointF>(16);

        canvas.FontSize = Math.Clamp(slotW * 0.24f, 9f, 12f);

        for (int i = 0; i < 16; i++)
        {
            float cx = artRect.X + slotW * (i + 0.5f);

            int upperFdi = ToothNotation.UpperArchFdi[i];
            float upperFrontWidth = FrontWidthFor(upperFdi, slotW);
            var upperFrontRect = new RectF(cx - upperFrontWidth / 2, upperFrontTop, upperFrontWidth, upperFrontHeight);
            float upperOcclusalWidth = OcclusalWidthFor(upperFdi, slotW);
            var upperOcclusalRect = new RectF(cx - upperOcclusalWidth / 2, upperOcclusalTop, upperOcclusalWidth, upperOcclusalHeight);

            _hitBounds[upperFdi] = CombineBounds(upperFrontRect, upperOcclusalRect);
            upperGumAnchors.Add(new PointF(upperFrontRect.Center.X, GetCrownBounds(upperFrontRect, upperFdi, upper: true).Y + 2));
            DrawToothState(canvas, upperFdi, upperFrontRect, upperOcclusalRect, upper: true);
            DrawToothLabel(canvas, upperFdi, upperFrontRect, upperLabelY);

            int lowerFdi = ToothNotation.LowerArchFdi[i];
            float lowerFrontWidth = FrontWidthFor(lowerFdi, slotW);
            var lowerFrontRect = new RectF(cx - lowerFrontWidth / 2, lowerFrontTop, lowerFrontWidth, lowerFrontHeight);
            float lowerOcclusalWidth = OcclusalWidthFor(lowerFdi, slotW);
            var lowerOcclusalRect = new RectF(cx - lowerOcclusalWidth / 2, lowerOcclusalTop, lowerOcclusalWidth, lowerOcclusalHeight);

            _hitBounds[lowerFdi] = CombineBounds(lowerFrontRect, lowerOcclusalRect);
            lowerGumAnchors.Add(new PointF(lowerFrontRect.Center.X, GetCrownBounds(lowerFrontRect, lowerFdi, upper: false).Bottom - 2));
            DrawToothState(canvas, lowerFdi, lowerFrontRect, lowerOcclusalRect, upper: false);
            DrawToothLabel(canvas, lowerFdi, lowerFrontRect, lowerLabelY);
        }

        DrawGuideDots(canvas, imageRect);
        DrawMidline(canvas, imageRect);
        DrawGumLine(canvas, upperGumAnchors);
        DrawGumLine(canvas, lowerGumAnchors);
    }

    private static void DrawGuideDots(ICanvas canvas, RectF rect)
    {
        canvas.StrokeColor = Color.FromArgb("#EEF1F8");
        canvas.StrokeSize = 1;

        for (int row = 0; row < 3; row++)
        {
            float y = rect.Y + 18 + row * 10;
            for (int col = 0; col < 28; col++)
            {
                float x = rect.X + 28 + col * ((rect.Width - 56) / 27f);
                canvas.DrawCircle(x, y, 1.1f);
            }
        }
    }

    private static void DrawMidline(ICanvas canvas, RectF rect)
    {
        canvas.StrokeColor = Color.FromArgb("#E9EBF3");
        canvas.StrokeSize = 1;
        canvas.StrokeDashPattern = [4, 4];
        float midX = rect.X + rect.Width / 2f;
        canvas.DrawLine(midX, rect.Y + 10, midX, rect.Bottom - 10);
        canvas.StrokeDashPattern = null;
    }

    private void DrawToothState(ICanvas canvas, int fdi, RectF frontRect, RectF occlusalRect, bool upper)
    {
        var record = Records.TryGetValue(fdi, out var entry) ? entry : null;
        var condition = record?.Condition ?? ToothCondition.Healthy;
        var crownRect = GetCrownBounds(frontRect, fdi, upper);
        var rootRect = GetRootBounds(frontRect, crownRect, upper);
        bool selected = SelectedTooth == fdi;

        if (selected)
        {
            canvas.StrokeColor = Color.FromArgb("#4E5BE6");
            canvas.StrokeSize = 2.2f;
            canvas.DrawEllipse(crownRect.X - 4, crownRect.Y - 4, crownRect.Width + 8, crownRect.Height + 8);
        }

        if (record is { HistoryCount: > 0 })
        {
            canvas.FillColor = Color.FromArgb("#4E5BE6");
            float badgeX = crownRect.Right + 5;
            float badgeY = upper ? crownRect.Y + 2 : crownRect.Bottom - 2;
            canvas.FillCircle(badgeX, badgeY, 3f);
        }

        if (condition == ToothCondition.Healthy)
            return;

        var accent = ConditionStyle.AccentColor(condition);
        var fill = ConditionStyle.FillColor(condition);

        switch (condition)
        {
            case ToothCondition.Missing:
                DrawMissingMark(canvas, frontRect);
                DrawMissingMark(canvas, occlusalRect);
                break;
            case ToothCondition.Decayed:
                canvas.FillColor = accent;
                canvas.FillCircle(crownRect.Center.X, crownRect.Center.Y, 4.2f);
                canvas.FillCircle(occlusalRect.Center.X, occlusalRect.Center.Y, 3.5f);
                break;
            case ToothCondition.Filled:
                canvas.StrokeColor = accent;
                canvas.StrokeSize = 1.5f;
                canvas.DrawLine(crownRect.X + 4, crownRect.Center.Y, crownRect.Right - 4, crownRect.Center.Y);
                canvas.DrawLine(occlusalRect.X + 4, occlusalRect.Center.Y, occlusalRect.Right - 4, occlusalRect.Center.Y);
                break;
            case ToothCondition.Crowned:
                canvas.FillColor = Color.FromArgb("#55F3D577");
                canvas.FillEllipse(crownRect.X, crownRect.Y, crownRect.Width, crownRect.Height);
                break;
            case ToothCondition.RootCanal:
                canvas.StrokeColor = accent;
                canvas.StrokeSize = 1.6f;
                canvas.DrawLine(crownRect.Center.X, crownRect.Y + 3, crownRect.Center.X, upper ? rootRect.Y + 4 : rootRect.Bottom - 4);
                canvas.DrawLine(occlusalRect.Center.X, occlusalRect.Y + 3, occlusalRect.Center.X, occlusalRect.Bottom - 3);
                break;
            case ToothCondition.NeedsExtraction:
                canvas.FillColor = Color.FromArgb("#2EE07B72");
                canvas.FillEllipse(crownRect.X - 2, crownRect.Y - 2, crownRect.Width + 4, crownRect.Height + 4);
                canvas.StrokeColor = Color.FromArgb("#E07B72");
                canvas.StrokeSize = 1.4f;
                canvas.DrawLine(crownRect.X + 3, crownRect.Y + 3, crownRect.Right - 3, crownRect.Bottom - 3);
                break;
            case ToothCondition.Implant:
                canvas.FillColor = Color.FromArgb("#7ABDE9E1");
                float implantHeight = rootRect.Height * 0.54f;
                float implantY = upper ? rootRect.Y + rootRect.Height * 0.08f : rootRect.Bottom - implantHeight - rootRect.Height * 0.08f;
                canvas.FillRoundedRectangle(new RectF(crownRect.Center.X - 3, implantY, 6, implantHeight), 3);
                break;
            case ToothCondition.Bridge:
                canvas.FillColor = Color.FromArgb("#55A0785C");
                float bridgeY = upper ? crownRect.Y + crownRect.Height * 0.28f : crownRect.Bottom - crownRect.Height * 0.36f;
                canvas.FillRoundedRectangle(new RectF(crownRect.X + 3, bridgeY, crownRect.Width - 6, 6), 3);
                break;
        }

        if (condition is ToothCondition.Crowned or ToothCondition.NeedsExtraction)
        {
            canvas.StrokeColor = accent;
            canvas.StrokeSize = 1.2f;
            canvas.DrawEllipse(occlusalRect.X + 1, occlusalRect.Y + 1, occlusalRect.Width - 2, occlusalRect.Height - 2);
        }
        else if (condition is not ToothCondition.Missing)
        {
            canvas.StrokeColor = accent;
            canvas.StrokeSize = 1.1f;
            canvas.DrawEllipse(occlusalRect.Center.X - 5, occlusalRect.Center.Y - 5, 10, 10);
        }
    }

    private static void DrawMissingMark(ICanvas canvas, RectF rect)
    {
        canvas.StrokeColor = Color.FromArgb("#C5CDDF");
        canvas.StrokeSize = 1.35f;
        canvas.DrawLine(rect.X + rect.Width * 0.18f, rect.Y + rect.Height * 0.18f, rect.Right - rect.Width * 0.18f, rect.Bottom - rect.Height * 0.18f);
        canvas.DrawLine(rect.Right - rect.Width * 0.18f, rect.Y + rect.Height * 0.18f, rect.X + rect.Width * 0.18f, rect.Bottom - rect.Height * 0.18f);
    }

    private void DrawToothLabel(ICanvas canvas, int fdi, RectF rect, float y)
    {
        string label = UseUniversalNumbers ? ToothNotation.FdiToUniversal(fdi).ToString() : fdi.ToString();
        canvas.FontColor = Color.FromArgb("#98A2B7");
        canvas.DrawString(label, rect.X - 6, y, rect.Width + 12, 14, HorizontalAlignment.Center, VerticalAlignment.Center);
    }

    private static void DrawGumLine(ICanvas canvas, IReadOnlyList<PointF> anchors)
    {
        if (anchors.Count < 2)
            return;

        canvas.StrokeColor = Color.FromArgb("#EB726C");
        canvas.StrokeSize = 1.5f;

        for (int i = 1; i < anchors.Count; i++)
        {
            canvas.DrawLine(anchors[i - 1].X, anchors[i - 1].Y, anchors[i].X, anchors[i].Y);
        }
    }

    private static float FrontWidthFor(int fdi, float slotW) => (fdi % 10) switch
    {
        1 => slotW * 0.58f,
        2 => slotW * 0.62f,
        3 => slotW * 0.64f,
        4 => slotW * 0.70f,
        5 => slotW * 0.74f,
        6 => slotW * 0.90f,
        7 => slotW * 0.84f,
        8 => slotW * 0.80f,
        _ => slotW * 0.66f
    };

    private static float OcclusalWidthFor(int fdi, float slotW) => (fdi % 10) switch
    {
        1 => slotW * 0.62f,
        2 => slotW * 0.68f,
        3 => slotW * 0.74f,
        4 => slotW * 0.82f,
        5 => slotW * 0.88f,
        6 => slotW * 1.02f,
        7 => slotW * 0.96f,
        8 => slotW * 0.90f,
        _ => slotW * 0.78f
    };

    private static RectF GetCrownBounds(RectF frontRect, int fdi, bool upper)
    {
        var spec = ToothSpec.For(fdi % 10);
        float crownHeight = frontRect.Height * spec.CrownFraction;
        float crownWidth = frontRect.Width * spec.CrownWidth;
        float crownX = frontRect.Center.X - crownWidth / 2f;
        float crownY = upper ? frontRect.Bottom - crownHeight : frontRect.Y;
        return new RectF(crownX, crownY, crownWidth, crownHeight);
    }

    private static RectF GetRootBounds(RectF frontRect, RectF crownRect, bool upper) => upper
        ? new RectF(frontRect.X, frontRect.Y, frontRect.Width, crownRect.Y - frontRect.Y + 4)
        : new RectF(frontRect.X, crownRect.Bottom - 4, frontRect.Width, frontRect.Bottom - crownRect.Bottom + 4);

    private static RectF CombineBounds(RectF a, RectF b)
    {
        float x = Math.Min(a.X, b.X);
        float y = Math.Min(a.Y, b.Y);
        float right = Math.Max(a.Right, b.Right);
        float bottom = Math.Max(a.Bottom, b.Bottom);
        return new RectF(x, y, right - x, bottom - y);
    }

    private static RectF GetAspectFitRect(RectF bounds, float sourceWidth, float sourceHeight)
    {
        float scale = Math.Min(bounds.Width / sourceWidth, bounds.Height / sourceHeight);
        float width = sourceWidth * scale;
        float height = sourceHeight * scale;
        float x = bounds.X + (bounds.Width - width) / 2f;
        float y = bounds.Y + (bounds.Height - height) / 2f;
        return new RectF(x, y, width, height);
    }

    private static RectF GetContentRect(RectF imageRect)
    {
        float left = imageRect.X + imageRect.Width * (AssetContentBounds.X / AssetWidth);
        float top = imageRect.Y + imageRect.Height * (AssetContentBounds.Y / AssetHeight);
        float width = imageRect.Width * (AssetContentBounds.Width / AssetWidth);
        float height = imageRect.Height * (AssetContentBounds.Height / AssetHeight);
        return new RectF(left, top, width, height);
    }

    private sealed record ToothSpec(float CrownFraction, float CrownWidth)
    {
        public static ToothSpec For(int toothPosition) => toothPosition switch
        {
            1 or 2 => new(0.30f, 0.74f),
            3 => new(0.28f, 0.76f),
            4 or 5 => new(0.30f, 0.82f),
            6 => new(0.32f, 0.92f),
            7 or 8 => new(0.32f, 0.88f),
            _ => new(0.30f, 0.80f)
        };
    }
}
