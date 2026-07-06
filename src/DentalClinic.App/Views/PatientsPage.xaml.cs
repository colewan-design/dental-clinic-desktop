using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

public partial class PatientsPage : ContentPage
{
    private readonly ApiClient _api;
    private CancellationTokenSource? _searchDebounce;

    public PatientsPage(ApiClient api)
    {
        InitializeComponent();
        _api = api;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync(Search.Text);
    }

    private async Task LoadAsync(string? query)
    {
        try
        {
            var take = string.IsNullOrWhiteSpace(query) ? 200 : 100;
            PatientList.ItemsSource = await _api.SearchPatientsAsync(query, take: take);
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnSearchTextChanged(object? sender, TextChangedEventArgs e)
    {
        // debounce typing
        _searchDebounce?.Cancel();
        var cts = _searchDebounce = new CancellationTokenSource();
        try
        {
            await Task.Delay(300, cts.Token);
            await LoadAsync(e.NewTextValue);
        }
        catch (TaskCanceledException) { }
    }

    private async void OnPatientSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not PatientDto patient) return;
        PatientList.SelectedItem = null;
        await Shell.Current.Navigation.PushAsync(new PatientDetailPage(_api, patient.Id));
    }

    private async void OnAddPatientClicked(object? sender, TappedEventArgs e)
    {
        await Shell.Current.Navigation.PushAsync(new PatientEditPage(_api, null));
    }
}
