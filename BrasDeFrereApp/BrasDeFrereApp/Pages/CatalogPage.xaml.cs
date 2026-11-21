using System.Globalization;
using BrasDeFrereApp.Models;
using BrasDeFrereApp.Services;

namespace BrasDeFrereApp.Pages;

public partial class CatalogPage : ContentPage
{
    private readonly JobStorageService _storageService;
    private Guid? _editingItemId;

    public CatalogPage(JobStorageService storageService)
    {
        InitializeComponent();
        _storageService = storageService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshCatalogAsync();
    }

    private async Task RefreshCatalogAsync()
    {
        var items = await _storageService.GetCatalogAsync();
        BindableLayout.SetItemsSource(CatalogListLayout, items);
        CatalogCountLabel.Text = $"Meubles enregistrés ({items.Count})";
    }

    private void OnCatalogItemTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not FurnitureCatalogItem item)
            return;

        _editingItemId = item.Id;
        NameEntry.Text = item.Name;
        WeightEntry.Text = item.WeightKg.ToString("0.#", CultureInfo.InvariantCulture);
        PriceEntry.Text = item.Price.ToString("0.##", CultureInfo.InvariantCulture);
        LengthEntry.Text = item.LengthCm > 0 ? item.LengthCm.ToString("0.#", CultureInfo.InvariantCulture) : string.Empty;
        WidthEntry.Text = item.WidthCm > 0 ? item.WidthCm.ToString("0.#", CultureInfo.InvariantCulture) : string.Empty;
        HeightEntry.Text = item.HeightCm > 0 ? item.HeightCm.ToString("0.#", CultureInfo.InvariantCulture) : string.Empty;

        FormTitleLabel.Text = "Modifier le meuble";
        SaveCatalogButton.Text = "Enregistrer";
        CancelEditButton.IsVisible = true;
    }

    private void OnCancelEditClicked(object? sender, EventArgs e)
    {
        ResetForm();
    }

    private async void OnSaveCatalogItemClicked(object? sender, EventArgs e)
    {
        var name = NameEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            await DisplayAlert("Champ requis", "Veuillez entrer le nom du meuble.", "OK");
            return;
        }

        if (!TryParseDouble(WeightEntry.Text, out double weightKg) || weightKg < 0)
        {
            await DisplayAlert("Poids invalide", "Veuillez entrer un poids valide en kg (ex. 60).", "OK");
            return;
        }

        if (!TryParseDecimal(PriceEntry.Text, out decimal price) || price < 0)
        {
            await DisplayAlert("Prix invalide", "Veuillez entrer un prix valide en $ (ex. 55).", "OK");
            return;
        }

        if (!TryParseOptionalDimensions(
                LengthEntry.Text,
                WidthEntry.Text,
                HeightEntry.Text,
                out double lengthCm,
                out double widthCm,
                out double heightCm,
                out string? dimError))
        {
            await DisplayAlert("Dimensions invalides", dimError ?? "Vérifiez les dimensions entrées en cm.", "OK");
            return;
        }

        await _storageService.SaveCatalogItemAsync(new FurnitureCatalogItem
        {
            Id = _editingItemId ?? Guid.NewGuid(),
            Name = name,
            WeightKg = weightKg,
            LengthCm = lengthCm,
            WidthCm = widthCm,
            HeightCm = heightCm,
            Price = price
        });

        ResetForm();
        await RefreshCatalogAsync();
    }

    private async void OnDeleteCatalogItemClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: FurnitureCatalogItem item })
            return;

        bool confirm = await DisplayAlert(
            "Supprimer du catalogue",
            $"Supprimer « {item.Name} » du catalogue de meubles ?",
            "Supprimer",
            "Annuler");

        if (!confirm)
            return;

        if (_editingItemId == item.Id)
            ResetForm();

        await _storageService.DeleteCatalogItemAsync(item.Id);
        await RefreshCatalogAsync();
    }

    private void ResetForm()
    {
        _editingItemId = null;
        NameEntry.Text = string.Empty;
        WeightEntry.Text = string.Empty;
        PriceEntry.Text = string.Empty;
        LengthEntry.Text = string.Empty;
        WidthEntry.Text = string.Empty;
        HeightEntry.Text = string.Empty;
        FormTitleLabel.Text = "Ajouter un meuble au catalogue";
        SaveCatalogButton.Text = "+ Ajouter au catalogue";
        CancelEditButton.IsVisible = false;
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
