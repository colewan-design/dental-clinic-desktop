namespace DentalClinic.App.Controls;

/// <summary>Attached property for setting a hover cursor on a VisualElement (Windows only —
/// platform-specific handling lives in Platforms/Windows/CursorExtensions.cs).</summary>
public static class CursorBehavior
{
    public static readonly BindableProperty CursorProperty = BindableProperty.CreateAttached(
        "Cursor", typeof(CursorIcon), typeof(CursorBehavior), CursorIcon.Arrow, propertyChanged: OnCursorChanged);

    public static CursorIcon GetCursor(BindableObject view) => (CursorIcon)view.GetValue(CursorProperty);

    public static void SetCursor(BindableObject view, CursorIcon value) => view.SetValue(CursorProperty, value);

    private static void OnCursorChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not VisualElement element) return;
        var cursor = (CursorIcon)newValue;

        // Elements picking up this property via an implicit Style get it applied while still
        // under construction, before they have a Handler — calling ToPlatform() that early
        // reenters MAUI's handler-creation pipeline and crashes. Defer until the handler exists.
        if (element.Handler is not null)
        {
            Apply(element, cursor);
        }
        else
        {
            element.HandlerChanged += OnHandlerChanged;
        }

        void OnHandlerChanged(object? sender, EventArgs e)
        {
            element.HandlerChanged -= OnHandlerChanged;
            Apply(element, cursor);
        }
    }

    private static void Apply(VisualElement element, CursorIcon cursor)
    {
        var mauiContext = element.Handler?.MauiContext;
        if (mauiContext is null) return;
        element.SetCustomCursor(cursor, mauiContext);
    }
}
