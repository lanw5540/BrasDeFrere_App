using System.Globalization;
using BrasDeFrereApp.Models;
using BrasDeFrereApp.Services;

namespace BrasDeFrereApp.Pages;

public partial class InvoicePage : ContentPage, IQueryAttributable
{
    private static readonly CultureInfo FrenchCulture = new("fr-CA");
    private static readonly string[] InvoiceStatuses = { "Brouillon", "Envoyée", "Payée" };

    private readonly JobStorageService _storageService;
    private readonly InvoiceGeneratorService _invoiceGenerator;

    private MovingJob? _job;
    private bool _suppressEvents;

    public InvoicePage(JobStorageService storageService, InvoiceGeneratorService invoiceGenerator)
    {
        InitializeComponent();
        _storageService = storageService;
        _invoiceGenerator = invoiceGenerator;
        StatusPicker.ItemsSource = InvoiceStatuses;
    }

    public async void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("JobId", out var rawJobId) && Guid.TryParse(rawJobId?.ToString(), out var jobId))
        {
            _job = await _storageService.GetJobByIdAsync(jobId);
            if (_job is not null)
            {
                _job.EnsureInvoiceNumber();
                BindJobToUi();
            }
        }
    }

    private void BindJobToUi()
    {
        if (_job is null)
            return;

        _suppressEvents = true;

        Title = $"Facture {_job.InvoiceNumber}";
        InvoiceNumberLabel.Text = _job.InvoiceNumber;
        InvoiceDateLabel.Text = (_job.InvoiceDate ?? DateTime.Today).ToString("d MMMM yyyy", FrenchCulture);

        ClientNameLabel.Text = _job.ClientName;

        var contactParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(_job.ClientPhone)) contactParts.Add(_job.ClientPhone);
        if (!string.IsNullOrWhiteSpace(_job.ClientEmail)) contactParts.Add(_job.ClientEmail);
        if (!string.IsNullOrWhiteSpace(_job.HomeAddress)) contactParts.Add(_job.HomeAddress);
        ClientContactLabel.Text = string.Join("  •  ", contactParts);
        ClientContactLabel.IsVisible = contactParts.Count > 0;

        var moveDateText = _job.Date.ToString("d MMMM yyyy", FrenchCulture);
        var moveDetails = $"Déménagement : {moveDateText} à {_job.FormattedTime}";
        if (_job.HasRouteSummary)
            moveDetails += $"\n{_job.RouteSummary}";
        MoveDetailsLabel.Text = moveDetails;

        PaymentMethodLabel.IsVisible = _job.HasPaymentMethod;
        PaymentMethodLabel.Text = $"Méthode de paiement : {_job.PaymentMethod}";

        BindableLayout.SetItemsSource(InvoiceItemsLayout, _job.FurnitureItems);
        NoItemsLabel.IsVisible = _job.FurnitureItems.Count == 0;
        LoadSummaryLabel.Text = $"Charge totale : {_job.SummaryLine}";

        TravelFeeEntry.Text = _job.TravelFee > 0 ? _job.TravelFee.ToString("0.##", CultureInfo.InvariantCulture) : string.Empty;
        DiscountEntry.Text = _job.Discount > 0 ? _job.Discount.ToString("0.##", CultureInfo.InvariantCulture) : string.Empty;
        ApplyTaxesSwitch.IsToggled = _job.ApplyTaxes;

        var statusIndex = Array.FindIndex(InvoiceStatuses, s =>
            string.Equals(s, _job.InvoiceStatus, StringComparison.OrdinalIgnoreCase));
        StatusPicker.SelectedIndex = statusIndex >= 0 ? statusIndex : 0;

        _suppressEvents = false;

        RefreshTotalsDisplay();
    }

    private void OnAdjustmentsChanged(object? sender, TextChangedEventArgs e)
    {
        if (_suppressEvents || _job is null)
            return;

        ApplyInputsToJob();
        RefreshTotalsDisplay();
    }

    private void OnTaxesToggled(object? sender, ToggledEventArgs e)
    {
        if (_suppressEvents || _job is null)
            return;

        ApplyInputsToJob();
        RefreshTotalsDisplay();
    }

    private void ApplyInputsToJob()
    {
        if (_job is null)
            return;

        _job.TravelFee = TryParseDecimal(TravelFeeEntry.Text, out var travel) && travel >= 0 ? travel : 0m;
        _job.Discount = TryParseDecimal(DiscountEntry.Text, out var discount) && discount >= 0 ? discount : 0m;
        _job.ApplyTaxes = ApplyTaxesSwitch.IsToggled;
        _job.InvoiceStatus = StatusPicker.SelectedItem as string ?? "Brouillon";
    }

    private void RefreshTotalsDisplay()
    {
        if (_job is null)
            return;

        FurnitureSubtotalLabel.Text = $"{_job.TotalPrice:0.00} $";

        TravelFeeRow.IsVisible = _job.TravelFee > 0;
        TravelFeeDisplayLabel.Text = $"{_job.TravelFee:0.00} $";

        DiscountRow.IsVisible = _job.Discount > 0;
        DiscountDisplayLabel.Text = $"-{_job.Discount:0.00} $";

        SubtotalBeforeTaxLabel.Text = $"{_job.SubtotalBeforeTax:0.00} $";

        TpsRow.IsVisible = _job.ApplyTaxes;
        TvqRow.IsVisible = _job.ApplyTaxes;
        TpsLabel.Text = $"{_job.TpsAmount:0.00} $";
        TvqLabel.Text = $"{_job.TvqAmount:0.00} $";

        GrandTotalLabel.Text = $"{_job.GrandTotal:0.00} $";
    }

    private async Task PersistInvoiceAsync()
    {
        if (_job is null)
            return;

        ApplyInputsToJob();
        _job.EnsureInvoiceNumber();
        await _storageService.SaveJobAsync(_job);
        RefreshTotalsDisplay();
    }

    private async void OnSaveInvoiceClicked(object? sender, EventArgs e)
    {
        if (_job is null)
            return;

        await PersistInvoiceAsync();
        await DisplayAlert("Facture enregistrée", $"La facture {_job.InvoiceNumber} a été sauvegardée ({_job.GrandTotal:0.00} $).", "OK");
    }

    private async void OnShareInvoiceClicked(object? sender, EventArgs e)
    {
        if (_job is null)
            return;

        await PersistInvoiceAsync();

        try
        {
            var filePath = await _invoiceGenerator.SaveHtmlInvoiceToCacheAsync(_job);
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = $"Facture {_job.InvoiceNumber} — Bras de Frère",
                File = new ShareFile(filePath, "text/html")
            });
        }
        catch (Exception ex)
        {
            await DisplayAlert("Partage impossible", $"Erreur lors du partage : {ex.Message}", "OK");
        }
    }

    private async void OnEmailInvoiceClicked(object? sender, EventArgs e)
    {
        if (_job is null)
            return;

        await PersistInvoiceAsync();

        try
        {
            if (Email.Default.IsComposeSupported)
            {
                var filePath = await _invoiceGenerator.SaveHtmlInvoiceToCacheAsync(_job);
                var message = new EmailMessage
                {
                    Subject = $"Facture {_job.InvoiceNumber} — Bras de Frère",
                    Body = _invoiceGenerator.BuildPlainTextInvoice(_job),
                    BodyFormat = EmailBodyFormat.PlainText,
                    To = !string.IsNullOrWhiteSpace(_job.ClientEmail)
                        ? new List<string> { _job.ClientEmail }
                        : new List<string>()
                };
                message.Attachments?.Add(new EmailAttachment(filePath, "text/html"));

                await Email.Default.ComposeAsync(message);
                return;
            }
        }
        catch (FeatureNotSupportedException)
        {
            // Repli vers le partage standard si aucune application courriel n'est configurée
        }
        catch (Exception ex)
        {
            await DisplayAlert("Courriel", $"Impossible d'ouvrir l'application courriel : {ex.Message}", "OK");
            return;
        }

        await DisplayAlert(
            "Aucune app courriel",
            "Aucune application courriel n'est configurée sur cet appareil. Le menu de partage va s'ouvrir à la place.",
            "OK");

        var fallbackFile = await _invoiceGenerator.SaveHtmlInvoiceToCacheAsync(_job);
        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = $"Facture {_job.InvoiceNumber} — Bras de Frère",
            File = new ShareFile(fallbackFile, "text/html")
        });
    }

    private async void OnCopyTextClicked(object? sender, EventArgs e)
    {
        if (_job is null)
            return;

        await PersistInvoiceAsync();
        var text = _invoiceGenerator.BuildPlainTextInvoice(_job);
        await Clipboard.Default.SetTextAsync(text);
        await DisplayAlert("Copié", "Le résumé de la facture a été copié dans le presse-papiers.", "OK");
    }

    private static bool TryParseDecimal(string? input, out decimal value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var normalized = input.Trim().Replace(',', '.');
        return decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
    }
}
