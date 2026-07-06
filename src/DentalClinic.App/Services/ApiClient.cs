using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DentalClinic.Shared;

namespace DentalClinic.App.Services;

public class ApiException(string message) : Exception(message);

/// <summary>Typed client for the DentalClinic.Api backend.</summary>
public class ApiClient
{
    // Local development URL; make configurable (settings page) when deploying to the clinic network.
    private const string BaseUrl = "http://localhost:5210";

    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _http = new() { BaseAddress = new Uri(BaseUrl), Timeout = TimeSpan.FromSeconds(15) };

    public Session Session { get; } = new();

    // ---------- Auth ----------

    public async Task LoginAsync(string username, string password)
    {
        var response = await SendAsync(HttpMethod.Post, "api/auth/login", new LoginRequest(username, password));
        var login = await ReadAsync<LoginResponse>(response);
        Session.Token = login.Token;
        Session.UserId = login.UserId;
        Session.FullName = login.FullName;
        Session.Role = login.Role;
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);
    }

    public void Logout()
    {
        Session.Clear();
        _http.DefaultRequestHeaders.Authorization = null;
    }

    // ---------- Patients ----------

    public Task<List<PatientDto>> SearchPatientsAsync(string? query = null, int skip = 0, int? take = null)
    {
        var parts = new List<string> { $"q={Uri.EscapeDataString(query ?? "")}" };
        if (skip > 0) parts.Add($"skip={skip}");
        if (take is not null) parts.Add($"take={take}");
        return GetAsync<List<PatientDto>>($"api/patients?{string.Join("&", parts)}");
    }

    public Task<PatientDto> GetPatientAsync(int id) =>
        GetAsync<PatientDto>($"api/patients/{id}");

    public async Task<PatientDto> SavePatientAsync(PatientDto patient)
    {
        var response = patient.Id == 0
            ? await SendAsync(HttpMethod.Post, "api/patients", patient)
            : await SendAsync(HttpMethod.Put, $"api/patients/{patient.Id}", patient);
        return await ReadAsync<PatientDto>(response);
    }

    // ---------- Odontogram ----------

    public Task<List<ToothRecordDto>> GetToothChartAsync(int patientId) =>
        GetAsync<List<ToothRecordDto>>($"api/patients/{patientId}/teeth");

    public Task<List<ToothHistoryEntryDto>> GetToothHistoryAsync(int patientId, int toothNumber) =>
        GetAsync<List<ToothHistoryEntryDto>>($"api/patients/{patientId}/teeth/{toothNumber}/history");

    public async Task<ToothHistoryEntryDto> AddToothHistoryAsync(int patientId, int toothNumber, CreateToothHistoryRequest request)
    {
        var response = await SendAsync(HttpMethod.Post, $"api/patients/{patientId}/teeth/{toothNumber}/history", request);
        return await ReadAsync<ToothHistoryEntryDto>(response);
    }

    // ---------- Appointments ----------

    public Task<List<AppointmentDto>> GetAppointmentsAsync(
        DateTime? from = null,
        DateTime? to = null,
        int? patientId = null,
        int skip = 0,
        int? take = null)
    {
        var parts = new List<string>();
        if (from is not null) parts.Add($"from={Uri.EscapeDataString(from.Value.ToString("O"))}");
        if (to is not null) parts.Add($"to={Uri.EscapeDataString(to.Value.ToString("O"))}");
        if (patientId is not null) parts.Add($"patientId={patientId}");
        if (skip > 0) parts.Add($"skip={skip}");
        if (take is not null) parts.Add($"take={take}");
        string qs = parts.Count > 0 ? "?" + string.Join("&", parts) : "";
        return GetAsync<List<AppointmentDto>>($"api/appointments{qs}");
    }

    public async Task<AppointmentDto> CreateAppointmentAsync(CreateAppointmentRequest request)
    {
        var response = await SendAsync(HttpMethod.Post, "api/appointments", request);
        return await ReadAsync<AppointmentDto>(response);
    }

    public Task SetAppointmentStatusAsync(int id, AppointmentStatus status) =>
        SendAsync(HttpMethod.Put, $"api/appointments/{id}/status", status);

    public Task<List<UserDto>> GetDentistsAsync() =>
        GetAsync<List<UserDto>>("api/appointments/dentists");

    // ---------- Dashboard / Reports ----------

    public Task<DashboardSummaryDto> GetDashboardSummaryAsync() =>
        GetAsync<DashboardSummaryDto>("api/dashboard/summary");

    public Task<ReportsDto> GetReportsAsync() =>
        GetAsync<ReportsDto>("api/reports/summary");

    // ---------- Staff ----------

    public Task<List<StaffDto>> GetStaffAsync(bool includeInactive = false) =>
        GetAsync<List<StaffDto>>($"api/staff?includeInactive={includeInactive}");

    public async Task<StaffDto> CreateStaffAsync(CreateStaffRequest request) =>
        await ReadAsync<StaffDto>(await SendAsync(HttpMethod.Post, "api/staff", request));

    public async Task<StaffDto> UpdateStaffAsync(int id, UpdateStaffRequest request) =>
        await ReadAsync<StaffDto>(await SendAsync(HttpMethod.Put, $"api/staff/{id}", request));

    public Task SetStaffActiveAsync(int id, bool active) =>
        SendAsync(HttpMethod.Put, $"api/staff/{id}/{(active ? "activate" : "deactivate")}", null);

    // ---------- Treatments ----------

    public Task<List<TreatmentTypeDto>> GetTreatmentTypesAsync(bool activeOnly = false) =>
        GetAsync<List<TreatmentTypeDto>>($"api/treatments?activeOnly={activeOnly}");

    public async Task<TreatmentTypeDto> SaveTreatmentTypeAsync(TreatmentTypeDto dto)
    {
        var response = dto.Id == 0
            ? await SendAsync(HttpMethod.Post, "api/treatments", dto)
            : await SendAsync(HttpMethod.Put, $"api/treatments/{dto.Id}", dto);
        return await ReadAsync<TreatmentTypeDto>(response);
    }

    public Task DeactivateTreatmentTypeAsync(int id) =>
        SendAsync(HttpMethod.Put, $"api/treatments/{id}/deactivate", null);

    // ---------- Invoices / Sales ----------

    public Task<List<InvoiceDto>> GetInvoicesAsync(
        int? patientId = null,
        InvoiceStatus? status = null,
        DateTime? from = null,
        DateTime? to = null,
        int skip = 0,
        int? take = null)
    {
        var parts = new List<string>();
        if (patientId is not null) parts.Add($"patientId={patientId}");
        if (status is not null) parts.Add($"status={status}");
        if (from is not null) parts.Add($"from={Uri.EscapeDataString(from.Value.ToString("O"))}");
        if (to is not null) parts.Add($"to={Uri.EscapeDataString(to.Value.ToString("O"))}");
        if (skip > 0) parts.Add($"skip={skip}");
        if (take is not null) parts.Add($"take={take}");
        string qs = parts.Count > 0 ? "?" + string.Join("&", parts) : "";
        return GetAsync<List<InvoiceDto>>($"api/invoices{qs}");
    }

    public Task<InvoiceDto> GetInvoiceAsync(int id) =>
        GetAsync<InvoiceDto>($"api/invoices/{id}");

    public async Task<InvoiceDto> CreateInvoiceAsync(CreateInvoiceRequest request) =>
        await ReadAsync<InvoiceDto>(await SendAsync(HttpMethod.Post, "api/invoices", request));

    public async Task<InvoiceDto> RecordPaymentAsync(int invoiceId, CreatePaymentRequest request) =>
        await ReadAsync<InvoiceDto>(await SendAsync(HttpMethod.Post, $"api/invoices/{invoiceId}/payments", request));

    public Task CancelInvoiceAsync(int id) =>
        SendAsync(HttpMethod.Put, $"api/invoices/{id}/cancel", null);

    // ---------- Accounts ----------

    public Task<List<PatientAccountDto>> GetAccountsAsync() =>
        GetAsync<List<PatientAccountDto>>("api/accounts");

    public Task<List<LedgerEntryDto>> GetLedgerAsync(int patientId) =>
        GetAsync<List<LedgerEntryDto>>($"api/accounts/{patientId}/ledger");

    // ---------- Payment methods ----------

    public Task<List<PaymentMethodDto>> GetPaymentMethodsAsync(bool activeOnly = false) =>
        GetAsync<List<PaymentMethodDto>>($"api/payment-methods?activeOnly={activeOnly}");

    public async Task<PaymentMethodDto> SavePaymentMethodAsync(PaymentMethodDto dto)
    {
        var response = dto.Id == 0
            ? await SendAsync(HttpMethod.Post, "api/payment-methods", dto)
            : await SendAsync(HttpMethod.Put, $"api/payment-methods/{dto.Id}", dto);
        return await ReadAsync<PaymentMethodDto>(response);
    }

    public Task DeactivatePaymentMethodAsync(int id) =>
        SendAsync(HttpMethod.Put, $"api/payment-methods/{id}/deactivate", null);

    // ---------- Purchases ----------

    public Task<List<PurchaseDto>> GetPurchasesAsync(DateTime? from = null, DateTime? to = null, PurchaseCategory? category = null)
    {
        var parts = new List<string>();
        if (from is not null) parts.Add($"from={Uri.EscapeDataString(from.Value.ToString("O"))}");
        if (to is not null) parts.Add($"to={Uri.EscapeDataString(to.Value.ToString("O"))}");
        if (category is not null) parts.Add($"category={category}");
        string qs = parts.Count > 0 ? "?" + string.Join("&", parts) : "";
        return GetAsync<List<PurchaseDto>>($"api/purchases{qs}");
    }

    public async Task<PurchaseDto> CreatePurchaseAsync(CreatePurchaseRequest request) =>
        await ReadAsync<PurchaseDto>(await SendAsync(HttpMethod.Post, "api/purchases", request));

    public Task DeletePurchaseAsync(int id) =>
        SendAsync(HttpMethod.Delete, $"api/purchases/{id}", null);

    // ---------- Stock ----------

    public Task<List<StockItemDto>> GetStockItemsAsync(bool lowStockOnly = false) =>
        GetAsync<List<StockItemDto>>($"api/stock?lowStockOnly={lowStockOnly}");

    public async Task<StockItemDto> CreateStockItemAsync(CreateStockItemRequest request) =>
        await ReadAsync<StockItemDto>(await SendAsync(HttpMethod.Post, "api/stock", request));

    public async Task<StockItemDto> UpdateStockItemAsync(int id, UpdateStockItemRequest request) =>
        await ReadAsync<StockItemDto>(await SendAsync(HttpMethod.Put, $"api/stock/{id}", request));

    public async Task<StockItemDto> AdjustStockAsync(int id, AdjustStockRequest request) =>
        await ReadAsync<StockItemDto>(await SendAsync(HttpMethod.Post, $"api/stock/{id}/adjust", request));

    public Task<List<StockAdjustmentDto>> GetStockAdjustmentsAsync(int id) =>
        GetAsync<List<StockAdjustmentDto>>($"api/stock/{id}/adjustments");

    // ---------- Peripherals ----------

    public Task<List<PeripheralDto>> GetPeripheralsAsync(PeripheralStatus? status = null) =>
        GetAsync<List<PeripheralDto>>(status is null ? "api/peripherals" : $"api/peripherals?status={status}");

    public async Task<PeripheralDto> SavePeripheralAsync(PeripheralDto dto)
    {
        var response = dto.Id == 0
            ? await SendAsync(HttpMethod.Post, "api/peripherals", dto)
            : await SendAsync(HttpMethod.Put, $"api/peripherals/{dto.Id}", dto);
        return await ReadAsync<PeripheralDto>(response);
    }

    public Task SetPeripheralStatusAsync(int id, PeripheralStatus status) =>
        SendAsync(HttpMethod.Put, $"api/peripherals/{id}/status", status);

    // ---------- Support tickets ----------

    public Task<List<SupportTicketDto>> GetSupportTicketsAsync(SupportTicketStatus? status = null, SupportTicketPriority? priority = null)
    {
        var parts = new List<string>();
        if (status is not null) parts.Add($"status={status}");
        if (priority is not null) parts.Add($"priority={priority}");
        string qs = parts.Count > 0 ? "?" + string.Join("&", parts) : "";
        return GetAsync<List<SupportTicketDto>>($"api/support-tickets{qs}");
    }

    public async Task<SupportTicketDto> CreateSupportTicketAsync(CreateSupportTicketRequest request) =>
        await ReadAsync<SupportTicketDto>(await SendAsync(HttpMethod.Post, "api/support-tickets", request));

    public async Task<SupportTicketDto> SetTicketStatusAsync(int id, UpdateSupportTicketStatusRequest request) =>
        await ReadAsync<SupportTicketDto>(await SendAsync(HttpMethod.Put, $"api/support-tickets/{id}/status", request));

    // ---------- plumbing ----------

    private async Task<T> GetAsync<T>(string url)
    {
        var response = await SendAsync(HttpMethod.Get, url, null);
        return await ReadAsync<T>(response);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body)
    {
        try
        {
            var request = new HttpRequestMessage(method, url);
            if (body is not null)
                request.Content = JsonContent.Create(body, body.GetType(), options: JsonOpts);
            var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
                throw new ApiException(await ExtractErrorAsync(response));
            return response;
        }
        catch (HttpRequestException)
        {
            throw new ApiException($"Cannot reach the clinic server at {BaseUrl}. Is the API running?");
        }
        catch (TaskCanceledException)
        {
            throw new ApiException("The request timed out. Check the connection to the clinic server.");
        }
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(JsonOpts))!;

    private static async Task<string> ExtractErrorAsync(HttpResponseMessage response)
    {
        try
        {
            var doc = await response.Content.ReadFromJsonAsync<JsonElement>();
            if (doc.ValueKind == JsonValueKind.Object && doc.TryGetProperty("message", out var msg))
                return msg.GetString() ?? response.ReasonPhrase ?? "Request failed";
        }
        catch { /* not JSON */ }
        return $"{(int)response.StatusCode} {response.ReasonPhrase}";
    }
}
