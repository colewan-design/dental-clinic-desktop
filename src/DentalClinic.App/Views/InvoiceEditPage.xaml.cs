using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

public partial class InvoiceEditPage : ContentPage
{
    /// <summary>Controls for one editable line-item row, built imperatively (this app has no MVVM layer).</summary>
    private class LineItemRow
    {
        public required Grid Container { get; init; }
        public required Picker TreatmentPicker { get; init; }
        public required Entry DescriptionEntry { get; init; }
        public required Entry ToothEntry { get; init; }
        public required Entry QuantityEntry { get; init; }
        public required Entry UnitPriceEntry { get; init; }
    }

    private readonly ApiClient _api;
    private readonly List<LineItemRow> _rows = [];
    private List<PatientDto> _patients = [];
    private List<TreatmentTypeDto> _treatments = [];

    public event EventHandler? Saved;

    public InvoiceEditPage(ApiClient api)
    {
        InitializeComponent();
        _api = api;
        DueDatePicker.Date = DateTime.Today.AddDays(14);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            _patients = await _api.SearchPatientsAsync();
            _treatments = await _api.GetTreatmentTypesAsync(activeOnly: true);
            PatientPicker.ItemsSource = _patients.Select(p => p.FullName).ToList();
            if (_patients.Count > 0) PatientPicker.SelectedIndex = 0;

            if (_rows.Count == 0) AddLineItemRow();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private void OnAddLineClicked(object? sender, TappedEventArgs e) => AddLineItemRow();

    private void AddLineItemRow()
    {
        var treatmentPicker = new Picker
        {
            ItemsSource = new List<string> { "(Custom)" }.Concat(_treatments.Select(t => t.Name)).ToList(),
            SelectedIndex = 0,
            FontSize = 13
        };
        var descriptionEntry = new Entry { Placeholder = "Description", FontSize = 13 };
        var toothEntry = new Entry { Placeholder = "Tooth #", Keyboard = Keyboard.Numeric, FontSize = 13 };
        var quantityEntry = new Entry { Text = "1", Keyboard = Keyboard.Numeric, FontSize = 13 };
        var unitPriceEntry = new Entry { Placeholder = "0.00", Keyboard = Keyboard.Numeric, FontSize = 13 };
        var removeButton = new Button
        {
            Text = "", FontFamily = "Segoe MDL2 Assets", FontSize = 14,
            WidthRequest = 36, HeightRequest = 36, Padding = 0,
            BackgroundColor = (Color)Application.Current!.Resources["DangerSoft"],
            TextColor = (Color)Application.Current!.Resources["Danger"]
        };

        var grid = new Grid
        {
            ColumnDefinitions =
            [
                new ColumnDefinition(new GridLength(1.6, GridUnitType.Star)),
                new ColumnDefinition(new GridLength(1.6, GridUnitType.Star)),
                new ColumnDefinition(new GridLength(0.8, GridUnitType.Star)),
                new ColumnDefinition(new GridLength(0.6, GridUnitType.Star)),
                new ColumnDefinition(new GridLength(0.9, GridUnitType.Star)),
                new ColumnDefinition(GridLength.Auto)
            ],
            ColumnSpacing = 8
        };
        grid.Add(treatmentPicker, 0);
        grid.Add(descriptionEntry, 1);
        grid.Add(toothEntry, 2);
        grid.Add(quantityEntry, 3);
        grid.Add(unitPriceEntry, 4);
        grid.Add(removeButton, 5);

        var row = new LineItemRow
        {
            Container = grid,
            TreatmentPicker = treatmentPicker,
            DescriptionEntry = descriptionEntry,
            ToothEntry = toothEntry,
            QuantityEntry = quantityEntry,
            UnitPriceEntry = unitPriceEntry
        };

        treatmentPicker.SelectedIndexChanged += (_, _) =>
        {
            if (treatmentPicker.SelectedIndex > 0)
            {
                var t = _treatments[treatmentPicker.SelectedIndex - 1];
                descriptionEntry.Text = t.Name;
                unitPriceEntry.Text = t.DefaultPrice.ToString("0.##");
            }
            RecalculateTotal();
        };
        quantityEntry.TextChanged += (_, _) => RecalculateTotal();
        unitPriceEntry.TextChanged += (_, _) => RecalculateTotal();
        removeButton.Clicked += (_, _) =>
        {
            LineItemsContainer.Children.Remove(grid);
            _rows.Remove(row);
            RecalculateTotal();
        };

        _rows.Add(row);
        LineItemsContainer.Children.Add(grid);
        RecalculateTotal();
    }

    private void RecalculateTotal()
    {
        decimal total = 0;
        foreach (var row in _rows)
        {
            decimal.TryParse(row.UnitPriceEntry.Text, out decimal price);
            int.TryParse(row.QuantityEntry.Text, out int qty);
            total += price * Math.Max(qty, 0);
        }
        TotalLabel.Text = $"₱{total:N2}";
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;

        if (PatientPicker.SelectedIndex < 0)
        {
            ShowError("Choose a patient.");
            return;
        }

        var lineItems = new List<CreateInvoiceLineItemRequest>();
        foreach (var row in _rows)
        {
            if (string.IsNullOrWhiteSpace(row.DescriptionEntry.Text)) continue;
            if (!decimal.TryParse(row.UnitPriceEntry.Text, out decimal price) || price < 0) continue;
            int.TryParse(row.QuantityEntry.Text, out int qty);
            int.TryParse(row.ToothEntry.Text, out int tooth);

            lineItems.Add(new CreateInvoiceLineItemRequest
            {
                TreatmentTypeId = row.TreatmentPicker.SelectedIndex > 0 ? _treatments[row.TreatmentPicker.SelectedIndex - 1].Id : null,
                Description = row.DescriptionEntry.Text.Trim(),
                ToothNumber = tooth > 0 ? tooth : null,
                UnitPrice = price,
                Quantity = Math.Max(qty, 1)
            });
        }

        if (lineItems.Count == 0)
        {
            ShowError("Add at least one line item with a description and price.");
            return;
        }

        var request = new CreateInvoiceRequest
        {
            PatientId = _patients[PatientPicker.SelectedIndex].Id,
            DueDate = DueDatePicker.Date,
            Notes = string.IsNullOrWhiteSpace(NotesEntry.Text) ? null : NotesEntry.Text.Trim(),
            LineItems = lineItems
        };

        try
        {
            await _api.CreateInvoiceAsync(request);
            Saved?.Invoke(this, EventArgs.Empty);
            await Navigation.PopModalAsync();
        }
        catch (ApiException ex)
        {
            ShowError(ex.Message);
        }
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }

    private async void OnCancelClicked(object? sender, EventArgs e) => await Navigation.PopModalAsync();
}
