using System.Reflection;
using DentalClinic.App.Controls;
using Microsoft.Maui.Platform;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.UI.Core;

namespace DentalClinic.App.Controls;

/// <summary>
/// UIElement.ProtectedCursor is protected with no public setter, so the cursor swap on
/// pointer-enter/exit has to go through reflection — there is no supported public API for it.
/// </summary>
public static class CursorExtensions
{
    private static readonly string LogPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "dentalclinic_crash.log");

    public static void SetCustomCursor(this VisualElement visualElement, CursorIcon cursor, IMauiContext mauiContext)
    {
        var view = visualElement.ToPlatform(mauiContext);
        System.IO.File.AppendAllText(LogPath, $"{DateTime.Now:O} SetCustomCursor attached: {visualElement.GetType().Name} view={view.GetType().Name} cursor={cursor}\n");
        view.PointerEntered += OnPointerEntered;
        view.PointerExited += OnPointerExited;
        return;

        void OnPointerEntered(object sender, PointerRoutedEventArgs e)
        {
            try
            {
                view.ChangeCursor(InputCursor.CreateFromCoreCursor(new CoreCursor(ToCoreCursorType(cursor), 1)));
                System.IO.File.AppendAllText(LogPath, $"{DateTime.Now:O} PointerEntered -> set {cursor} OK\n");
            }
            catch (Exception ex)
            {
                System.IO.File.AppendAllText(LogPath, $"{DateTime.Now:O} PointerEntered -> EXCEPTION {ex}\n");
            }
        }

        void OnPointerExited(object sender, PointerRoutedEventArgs e) =>
            view.ChangeCursor(InputCursor.CreateFromCoreCursor(new CoreCursor(CoreCursorType.Arrow, 1)));
    }

    private static void ChangeCursor(this UIElement element, InputCursor cursor) =>
        typeof(UIElement).InvokeMember("ProtectedCursor",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.SetProperty | BindingFlags.Instance,
            null, element, [cursor]);

    private static CoreCursorType ToCoreCursorType(CursorIcon cursor) => cursor switch
    {
        CursorIcon.Hand => CoreCursorType.Hand,
        _ => CoreCursorType.Arrow
    };
}
