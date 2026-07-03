using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

public record InvoiceLineItemRow(InvoiceLineItemDto Dto)
{
    public string Description => Dto.Description;
    public string ToothText => Dto.ToothNumber is int t ? $"Tooth #{t}" : "";
    public string QuantityText => $"×{Dto.Quantity}";
    public string LineTotalText => $"₱{Dto.LineTotal:N2}";
}

public record PaymentRowDisplay(PaymentDto Dto)
{
    public string DateText => Dto.Date.ToString("MMM d, yyyy");
    public string Summary => $"{Dto.PaymentMethodName} · {Dto.RecordedByName}";
    public string AmountText => $"₱{Dto.Amount:N2}";
}

public partial class InvoiceDetailPage : ContentPage
{
    private readonly ApiClient _api;
    private readonly int _invoiceId;
    private List<PaymentMethodDto> _methods = [];

    public event EventHandler? Saved;

    public InvoiceDetailPage(ApiClient api, int invoiceId)
    {
        InitializeComponent();
        _api = api;
        _invoiceId = invoiceId;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            var invoice = await _api.GetInvoiceAsync(_invoiceId);

            HeaderLabel.Text = invoice.InvoiceNumber;
            PatientLabel.Text = $"{invoice.PatientName} · Issued {invoice.IssuedDate:MMM d, yyyy}"
                + (invoice.DueDate is DateTime due ? $" · Due {due:MMM d, yyyy}" : "");
            StatusLabel.Text = invoice.Status.ToString();
            (StatusBadge.BackgroundColor, StatusLabel.TextColor) = invoice.Status switch
            {
                InvoiceStatus.Paid => (Color.FromArgb("#E7F7EF"), Color.FromArgb("#12B76A")),
                InvoiceStatus.PartiallyPaid => (Color.FromArgb("#FEF4E6"), Color.FromArgb("#F79009")),
                InvoiceStatus.Cancelled => (Color.FromArgb("#F0F1F5"), Color.FromArgb("#98A0B3")),
                _ => (Color.FromArgb("#FDECEB"), Color.FromArgb("#F04438"))
            };

            LineItemsList.ItemsSource = invoice.LineItems.Select(l => new InvoiceLineItemRow(l)).ToList();
            PaymentsList.ItemsSource = invoice.Payments.Select(p => new PaymentRowDisplay(p)).ToList();
            PaymentsSection.IsVisible = invoice.Payments.Count > 0;

            TotalLabel.Text = $"₱{invoice.Total:N2}";
            PaidLabel.Text = $"₱{invoice.AmountPaid:N2}";
            BalanceLabel.Text = $"₱{invoice.Balance:N2}";
            BalanceLabel.TextColor = invoice.Balance > 0 ? Color.FromArgb("#F04438") : Color.FromArgb("#12B76A");

            bool canPay = _api.Session.CanManageBilling && invoice.Status != InvoiceStatus.Cancelled && invoice.Balance > 0;
            RecordPaymentSection.IsVisible = canPay;
            if (canPay && _methods.Count == 0)
            {
                _methods = await _api.GetPaymentMethodsAsync(activeOnly: true);
                MethodPicker.ItemsSource = _methods.Select(m => m.Name).ToList();
                if (_methods.Count > 0) MethodPicker.SelectedIndex = 0;
            }

            CancelInvoiceButton.IsVisible = _api.Session.Role == UserRole.Admin && invoice.Status != InvoiceStatus.Cancelled;
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnRecordPaymentClicked(object? sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;

        if (!decimal.TryParse(AmountEntry.Text, out decimal amount) || amount <= 0)
        {
            ShowError("Enter a valid payment amount.");
            return;
        }
        if (MethodPicker.SelectedIndex < 0)
        {
            ShowError("Choose a payment method.");
            return;
        }

        try
        {
            await _api.RecordPaymentAsync(_invoiceId, new CreatePaymentRequest
            {
                Amount = amount,
                PaymentMethodId = _methods[MethodPicker.SelectedIndex].Id,
                ReferenceNumber = string.IsNullOrWhiteSpace(ReferenceEntry.Text) ? null : ReferenceEntry.Text.Trim()
            });
            AmountEntry.Text = "";
            ReferenceEntry.Text = "";
            Saved?.Invoke(this, EventArgs.Empty);
            await LoadAsync();
        }
        catch (ApiException ex)
        {
            ShowError(ex.Message);
        }
    }

    private async void OnCancelInvoiceClicked(object? sender, EventArgs e)
    {
        bool confirm = await DisplayAlert("Cancel invoice", "This will mark the invoice as cancelled. Continue?", "Yes", "No");
        if (!confirm) return;

        try
        {
            await _api.CancelInvoiceAsync(_invoiceId);
            Saved?.Invoke(this, EventArgs.Empty);
            await LoadAsync();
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

    private async void OnCloseClicked(object? sender, EventArgs e) => await Navigation.PopModalAsync();
}
