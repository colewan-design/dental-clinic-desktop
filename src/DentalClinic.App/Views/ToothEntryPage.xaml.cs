using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

public partial class ToothEntryPage : ContentPage
{
    private readonly ApiClient _api;
    private readonly int _patientId;
    private readonly int _toothNumber;

    public event EventHandler? Saved;

    public ToothEntryPage(ApiClient api, int patientId, int toothNumber)
    {
        InitializeComponent();
        _api = api;
        _patientId = patientId;
        _toothNumber = toothNumber;

        HeaderLabel.Text = $"Tooth #{toothNumber} — {ToothNotation.ToothName(toothNumber)}";
        DatePicker.Date = DateTime.Today;

        ProcedurePicker.ItemsSource = Enum.GetValues<ProcedureType>().Select(p => p.ToString()).ToList();
        ProcedurePicker.SelectedIndex = 0;
        SurfacePicker.ItemsSource = Enum.GetValues<ToothSurface>().Select(s => s.ToString()).ToList();
        SurfacePicker.SelectedIndex = 0;
        ConditionPicker.ItemsSource = Enum.GetValues<ToothCondition>().Select(c => c.ToString()).ToList();
        ConditionPicker.SelectedIndex = 0;
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;
        var request = new CreateToothHistoryRequest
        {
            Date = DatePicker.Date,
            Procedure = Enum.GetValues<ProcedureType>()[ProcedurePicker.SelectedIndex],
            Surface = Enum.GetValues<ToothSurface>()[SurfacePicker.SelectedIndex],
            ConditionAfter = Enum.GetValues<ToothCondition>()[ConditionPicker.SelectedIndex],
            Notes = NotesEditor.Text?.Trim()
        };

        try
        {
            await _api.AddToothHistoryAsync(_patientId, _toothNumber, request);
            Saved?.Invoke(this, EventArgs.Empty);
            await Shell.Current.Navigation.PopModalAsync();
        }
        catch (ApiException ex)
        {
            ErrorLabel.Text = ex.Message;
            ErrorLabel.IsVisible = true;
        }
    }

    private async void OnCancelClicked(object? sender, EventArgs e) =>
        await Shell.Current.Navigation.PopModalAsync();
}
