using BrasDeFrereApp.Models;
using BrasDeFrereApp.Services;

namespace BrasDeFrereApp.Pages;

public partial class ClientsPage : ContentPage
{
    private readonly JobStorageService _storageService;
    private Guid? _editingClientId;

    public ClientsPage(JobStorageService storageService)
    {
        InitializeComponent();
        _storageService = storageService;
        PaymentMethodPicker.ItemsSource = PaymentMethods.All.ToList();
        _storageService.DataChanged += OnStorageDataChanged;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshClientsAsync();
    }

    private void OnStorageDataChanged(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(async () => await RefreshClientsAsync());
    }

    private async Task RefreshClientsAsync()
    {
        var clients = await _storageService.GetClientsAsync();
        BindableLayout.SetItemsSource(ClientsListLayout, clients);
        ClientsCountLabel.Text = $"Clients enregistrés ({clients.Count})";
        EmptyClientsCard.IsVisible = clients.Count == 0;
        ClientsListLayout.IsVisible = clients.Count > 0;
    }

    private void OnCopyHomeToPickupClicked(object? sender, EventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(HomeAddressEntry.Text))
            PickupAddressEntry.Text = HomeAddressEntry.Text.Trim();
    }

    private void OnClientTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not Client client)
            return;

        _editingClientId = client.Id;
        NameEntry.Text = client.Name;
        EmailEntry.Text = client.Email;
        PhoneEntry.Text = client.Phone;
        HomeAddressEntry.Text = client.HomeAddress;
        PickupAddressEntry.Text = client.DefaultPickupAddress;
        DropoffAddressEntry.Text = client.DefaultDropoffAddress;

        SelectPaymentMethod(client.PaymentMethod);

        FormTitleLabel.Text = "Modifier le client";
        SaveClientButton.Text = "Enregistrer";
        CancelEditButton.IsVisible = true;
    }

    private void OnCancelEditClicked(object? sender, EventArgs e)
    {
        ResetForm();
    }

    private async void OnSaveClientClicked(object? sender, EventArgs e)
    {
        var name = NameEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            await DisplayAlert("Champ requis", "Veuillez entrer le nom du client.", "OK");
            return;
        }

        var email = EmailEntry.Text?.Trim() ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(email) && !email.Contains('@'))
        {
            await DisplayAlert("Courriel invalide", "Veuillez entrer une adresse courriel valide.", "OK");
            return;
        }

        var client = new Client
        {
            Id = _editingClientId ?? Guid.NewGuid(),
            Name = name,
            Email = email,
            Phone = PhoneEntry.Text?.Trim() ?? string.Empty,
            HomeAddress = HomeAddressEntry.Text?.Trim() ?? string.Empty,
            DefaultPickupAddress = PickupAddressEntry.Text?.Trim() ?? string.Empty,
            DefaultDropoffAddress = DropoffAddressEntry.Text?.Trim() ?? string.Empty,
            PaymentMethod = PaymentMethodPicker.SelectedItem as string ?? string.Empty
        };

        await _storageService.SaveClientAsync(client);
        ResetForm();
        await RefreshClientsAsync();
    }

    private async void OnDeleteClientClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: Client client })
            return;

        bool confirm = await DisplayAlert(
            "Supprimer le client",
            $"Supprimer « {client.Name} » de la liste des clients ?",
            "Supprimer",
            "Annuler");

        if (!confirm)
            return;

        if (_editingClientId == client.Id)
            ResetForm();

        await _storageService.DeleteClientAsync(client.Id);
        await RefreshClientsAsync();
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

    private void ResetForm()
    {
        _editingClientId = null;
        NameEntry.Text = string.Empty;
        EmailEntry.Text = string.Empty;
        PhoneEntry.Text = string.Empty;
        HomeAddressEntry.Text = string.Empty;
        PickupAddressEntry.Text = string.Empty;
        DropoffAddressEntry.Text = string.Empty;
        PaymentMethodPicker.SelectedIndex = -1;

        FormTitleLabel.Text = "Enregistrer un client";
        SaveClientButton.Text = "+ Enregistrer le client";
        CancelEditButton.IsVisible = false;
    }
}
