using System.Collections.ObjectModel;
using System.Globalization;
using BrasDeFrereApp.Models;
using BrasDeFrereApp.Services;

namespace BrasDeFrereApp.Pages;

public partial class JobDetailPage : ContentPage, IQueryAttributable
{
    private readonly JobStorageService _storageService;
    private readonly ObservableCollection<JobFurnitureItem> _furnitureItems = new();

    private Guid _jobId = Guid.NewGuid();
    private Guid? _selectedClientId;
    private MovingJob? _loadedJob;
    private List<FurnitureCatalogItem> _catalogItems = new();
    private List<Client> _savedClients = new();
    private bool _suppressClientPickerEvent;

    public JobDetailPage(JobStorageService storageService)
    {
        InitializeComponent();
        _storageService = storageService;

        JobDatePicker.Date = DateTime.Today;
        JobTimePicker.Time = new TimeSpan(9, 0, 0);
        PaymentMethodPicker.ItemsSource = PaymentMethods.All.ToList();

        BindableLayout.SetItemsSource(FurnitureListLayout, _furnitureItems);
        UpdateTotals();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_loadedJob is not null)
        {
            var refreshed = await _storageService.GetJobByIdAsync(_jobId);
            if (refreshed is not null)
            {
                _loadedJob = refreshed;
                InvoiceButton.Text = refreshed.HasInvoice
                    ? $"Voir la facture ({refreshed.InvoiceNumber})"
                    : "Créer une facture";
            }
        }
    }

    public async void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        await LoadCatalogAsync();
        await LoadClientsAsync();

        if (query.TryGetValue("JobId", out var rawJobId) && Guid.TryParse(rawJobId?.ToString(), out var jobId))
        {
            var existingJob = await _storageService.GetJobByIdAsync(jobId);
            if (existingJob is not null)
            {
                _loadedJob = existingJob;
                _jobId = existingJob.Id;
                _selectedClientId = existingJob.ClientId;
                Title = "Modifier la job";
                DeleteJobButton.IsVisible = true;
                InvoiceButton.Text = existingJob.HasInvoice
                    ? $"Voir la facture ({existingJob.InvoiceNumber})"
                    : "Créer une facture";

                ClientNameEntry.Text = existingJob.ClientName;
                ClientEmailEntry.Text = existingJob.ClientEmail;
                HomeAddressEntry.Text = existingJob.HomeAddress;
                ClientPhoneEntry.Text = existingJob.ClientPhone;
                PickupAddressEntry.Text = existingJob.PickupAddress;
                DropoffAddressEntry.Text = existingJob.DropoffAddress;
                SelectPaymentMethod(existingJob.PaymentMethod);
                NotesEditor.Text = existingJob.Notes;
                JobDatePicker.Date = existingJob.Date.Date;
                JobTimePicker.Time = existingJob.StartTime;

                _furnitureItems.Clear();
                foreach (var item in existingJob.FurnitureItems)
                    _furnitureItems.Add(item);

                UpdateTotals();
                return;
            }
        }

        _loadedJob = null;
        _jobId = Guid.NewGuid();
        _selectedClientId = null;
        Title = "Nouvelle job";
        DeleteJobButton.IsVisible = false;
        InvoiceButton.Text = "Créer une facture";

        if (query.TryGetValue("SelectedDate", out var rawDate) && rawDate is DateTime selectedDate)
        {
            JobDatePicker.Date = selectedDate.Date;
        }
    }

    private async Task LoadCatalogAsync()
    {
        _catalogItems = await _storageService.GetCatalogAsync();
        CatalogPicker.ItemsSource = _catalogItems;
    }

    private async Task LoadClientsAsync()
    {
        _savedClients = await _storageService.GetClientsAsync();
        _suppressClientPickerEvent = true;
        ExistingClientPicker.ItemsSource = _savedClients;
        ExistingClientPicker.SelectedIndex = -1;
        ExistingClientSection.IsVisible = _savedClients.Count > 0;
        _suppressClientPickerEvent = false;
    }

    private void OnExistingClientSelected(object? sender, EventArgs e)
    {
        if (_suppressClientPickerEvent)
            return;

        if (ExistingClientPicker.SelectedItem is not Client client)
            return;

        _selectedClientId = client.Id;
        ClientNameEntry.Text = client.Name;
        ClientEmailEntry.Text = client.Email;
        ClientPhoneEntry.Text = client.Phone;
        HomeAddressEntry.Text = client.HomeAddress;
        PickupAddressEntry.Text = !string.IsNullOrWhiteSpace(client.DefaultPickupAddress)
            ? client.DefaultPickupAddress
            : client.HomeAddress;
        DropoffAddressEntry.Text = client.DefaultDropoffAddress;
        SelectPaymentMethod(client.PaymentMethod);
    }

    private void OnCopyHomeToPickupClicked(object? sender, EventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(HomeAddressEntry.Text))
            PickupAddressEntry.Text = HomeAddressEntry.Text.Trim();
    }

    private void SelectPaymentMethod(string paymentMethod)
    {
        if (string.IsNullOrWhiteSpace(paymentMethod))
        {
            PaymentMethodPicker.SelectedIndex = -1;
            return;
        }

        for (int i = 0; i < PaymentMethods.All.Count; i++)
        {
            if (string.Equals(PaymentMethods.All[i], paymentMethod, StringComparison.OrdinalIgnoreCase))
            {
                PaymentMethodPicker.SelectedIndex = i;
                return;
            }
        }

        PaymentMethodPicker.SelectedIndex = -1;
    }

    private async void OnAddFromCatalogClicked(object? sender, EventArgs e)
    {
        if (CatalogPicker.SelectedItem is not FurnitureCatalogItem selected)
        {
            await DisplayAlert("Catalogue", "Sélectionnez d'abord un meuble dans la liste.", "OK");
            return;
        }

        AddOrIncrementFurniture(
            selected.Name,
            selected.WeightKg,
            selected.LengthCm,
            selected.WidthCm,
            selected.HeightCm,
            selected.Price);

        CatalogPicker.SelectedIndex = -1;
    }

    private async void OnAddCustomFurnitureClicked(object? sender, EventArgs e)
    {
        var name = CustomNameEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            await DisplayAlert("Champ requis", "Veuillez entrer le nom du meuble.", "OK");
            return;
        }

        if (!TryParseDouble(CustomWeightEntry.Text, out double weightKg) || weightKg < 0)
        {
            await DisplayAlert("Poids invalide", "Veuillez entrer un poids valide en kg (ex. 45).", "OK");
            return;
        }

        if (!TryParseDecimal(CustomPriceEntry.Text, out decimal price) || price < 0)
        {
            await DisplayAlert("Prix invalide", "Veuillez entrer un prix valide en $ (ex. 50).", "OK");
            return;
        }

        if (!TryParseOptionalDimensions(
                CustomLengthEntry.Text,
                CustomWidthEntry.Text,
                CustomHeightEntry.Text,
                out double lengthCm,
                out double widthCm,
                out double heightCm,
                out string? dimError))
        {
            await DisplayAlert("Dimensions invalides", dimError ?? "Vérifiez les dimensions entrées en cm.", "OK");
            return;
        }

        AddOrIncrementFurniture(name, weightKg, lengthCm, widthCm, heightCm, price);

        if (SaveToCatalogCheckBox.IsChecked)
        {
            await _storageService.SaveCatalogItemAsync(new FurnitureCatalogItem
            {
                Name = name,
                WeightKg = weightKg,
                LengthCm = lengthCm,
                WidthCm = widthCm,
                HeightCm = heightCm,
                Price = price
            });
            await LoadCatalogAsync();
        }

        CustomNameEntry.Text = string.Empty;
        CustomWeightEntry.Text = string.Empty;
        CustomPriceEntry.Text = string.Empty;
        CustomLengthEntry.Text = string.Empty;
        CustomWidthEntry.Text = string.Empty;
        CustomHeightEntry.Text = string.Empty;
        SaveToCatalogCheckBox.IsChecked = false;
    }

    private void AddOrIncrementFurniture(
        string name,
        double weightKg,
        double lengthCm,
        double widthCm,
        double heightCm,
        decimal price)
    {
        var existing = _furnitureItems.FirstOrDefault(f =>
            string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase) &&
            Math.Abs(f.UnitWeightKg - weightKg) < 0.01 &&
            Math.Abs(f.LengthCm - lengthCm) < 0.01 &&
            Math.Abs(f.WidthCm - widthCm) < 0.01 &&
            Math.Abs(f.HeightCm - heightCm) < 0.01 &&
            f.UnitPrice == price);

        if (existing is not null)
        {
            existing.Quantity++;
        }
        else
        {
            _furnitureItems.Add(new JobFurnitureItem
            {
                Name = name,
                UnitWeightKg = weightKg,
                LengthCm = lengthCm,
                WidthCm = widthCm,
                HeightCm = heightCm,
                UnitPrice = price,
                Quantity = 1
            });
        }

        UpdateTotals();
    }

    private void OnIncreaseQuantityClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: JobFurnitureItem item })
        {
            item.Quantity++;
            UpdateTotals();
        }
    }

    private void OnDecreaseQuantityClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: JobFurnitureItem item })
        {
            if (item.Quantity > 1)
                item.Quantity--;
            else
                _furnitureItems.Remove(item);

            UpdateTotals();
        }
    }

    private void OnRemoveFurnitureClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: JobFurnitureItem item })
        {
            _furnitureItems.Remove(item);
            UpdateTotals();
        }
    }

    private void UpdateTotals()
    {
        int totalCount = _furnitureItems.Sum(f => f.Quantity);
        double totalWeight = _furnitureItems.Sum(f => f.TotalWeightKg);
        double totalVolume = _furnitureItems.Sum(f => f.TotalVolumeM3);
        decimal totalPrice = _furnitureItems.Sum(f => f.TotalPrice);

        EmptyFurnitureLabel.IsVisible = _furnitureItems.Count == 0;
        TotalCountLabel.Text = totalCount.ToString();
        TotalWeightLabel.Text = $"{totalWeight:0.#} kg";
        TotalVolumeLabel.Text = $"{totalVolume:0.##} m³";
        TotalPriceLabel.Text = $"{totalPrice:0.00} $";
    }

    private async Task<MovingJob?> SaveCurrentJobAsync()
    {
        var clientName = ClientNameEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(clientName))
        {
            await DisplayAlert("Nom du client requis", "Veuillez entrer le nom du client avant d'enregistrer la job.", "OK");
            return null;
        }

        var clientEmail = ClientEmailEntry.Text?.Trim() ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(clientEmail) && !clientEmail.Contains('@'))
        {
            await DisplayAlert("Courriel invalide", "Veuillez entrer une adresse courriel valide.", "OK");
            return null;
        }

        var homeAddress = HomeAddressEntry.Text?.Trim() ?? string.Empty;
        var clientPhone = ClientPhoneEntry.Text?.Trim() ?? string.Empty;
        var pickupAddress = PickupAddressEntry.Text?.Trim() ?? string.Empty;
        var dropoffAddress = DropoffAddressEntry.Text?.Trim() ?? string.Empty;
        var paymentMethod = PaymentMethodPicker.SelectedItem as string ?? string.Empty;

        // Enregistrer / mettre à jour la fiche client automatiquement dans le répertoire Clients
        var savedClient = await _storageService.SaveClientAsync(new Client
        {
            Id = _selectedClientId ?? Guid.NewGuid(),
            Name = clientName,
            Email = clientEmail,
            HomeAddress = homeAddress,
            Phone = clientPhone,
            DefaultPickupAddress = pickupAddress,
            DefaultDropoffAddress = dropoffAddress,
            PaymentMethod = paymentMethod
        });

        _selectedClientId = savedClient.Id;

        var job = new MovingJob
        {
            Id = _jobId,
            ClientId = savedClient.Id,
            ClientName = clientName,
            ClientEmail = clientEmail,
            HomeAddress = homeAddress,
            ClientPhone = clientPhone,
            PickupAddress = pickupAddress,
            DropoffAddress = dropoffAddress,
            PaymentMethod = paymentMethod,
            Notes = NotesEditor.Text?.Trim() ?? string.Empty,
            Date = JobDatePicker.Date.Date,
            StartTime = JobTimePicker.Time,
            FurnitureItems = _furnitureItems.ToList(),
            InvoiceNumber = _loadedJob?.InvoiceNumber ?? string.Empty,
            InvoiceDate = _loadedJob?.InvoiceDate,
            TravelFee = _loadedJob?.TravelFee ?? 0m,
            Discount = _loadedJob?.Discount ?? 0m,
            ApplyTaxes = _loadedJob?.ApplyTaxes ?? true,
            InvoiceStatus = _loadedJob?.InvoiceStatus ?? string.Empty
        };

        await _storageService.SaveJobAsync(job);
        _loadedJob = job;
        return job;
    }

    private async void OnSaveJobClicked(object? sender, EventArgs e)
    {
        var saved = await SaveCurrentJobAsync();
        if (saved is not null)
            await Shell.Current.GoToAsync("..");
    }

    private async void OnOpenInvoiceClicked(object? sender, EventArgs e)
    {
        var saved = await SaveCurrentJobAsync();
        if (saved is null)
            return;

        await Shell.Current.GoToAsync(nameof(InvoicePage), new Dictionary<string, object>
        {
            ["JobId"] = saved.Id.ToString()
        });
    }

    private async void OnDeleteJobClicked(object? sender, EventArgs e)
    {
        bool confirmed = await DisplayAlert(
            "Supprimer la job",
            "Voulez-vous vraiment supprimer cette job du calendrier ?",
            "Supprimer",
            "Annuler");

        if (!confirmed)
            return;

        await _storageService.DeleteJobAsync(_jobId);
        await Shell.Current.GoToAsync("..");
    }

    private static bool TryParseOptionalDimensions(
        string? lengthText,
        string? widthText,
        string? heightText,
        out double lengthCm,
        out double widthCm,
        out double heightCm,
        out string? error)
    {
        lengthCm = 0;
        widthCm = 0;
        heightCm = 0;
        error = null;

        bool hasL = !string.IsNullOrWhiteSpace(lengthText);
        bool hasW = !string.IsNullOrWhiteSpace(widthText);
        bool hasH = !string.IsNullOrWhiteSpace(heightText);

        if (!hasL && !hasW && !hasH)
            return true;

        if (!hasL || !hasW || !hasH)
        {
            error = "Remplissez les 3 dimensions (Longueur, Largeur et Hauteur en cm) ou laissez les 3 champs vides.";
            return false;
        }

        if (!TryParseDouble(lengthText, out lengthCm) || lengthCm <= 0 ||
            !TryParseDouble(widthText, out widthCm) || widthCm <= 0 ||
            !TryParseDouble(heightText, out heightCm) || heightCm <= 0)
        {
            error = "Les dimensions doivent être des nombres positifs en cm (ex. 200, 90, 85).";
            return false;
        }

        return true;
    }

    private static bool TryParseDouble(string? input, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var normalized = input.Trim().Replace(',', '.');
        return double.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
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
