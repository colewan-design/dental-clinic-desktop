using DentalClinic.App.Services;
using DentalClinic.App.Views;

namespace DentalClinic.App;

public partial class App : Application
{
    private readonly ApiClient _api;

    public App(ApiClient api)
    {
        InitializeComponent();
        _api = api;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new LoginPage(_api))
        {
            Title = "Cole Dental",
            Width = 1280,
            Height = 840,
            MinimumWidth = 1000,
            MinimumHeight = 700
        };
    }
}
