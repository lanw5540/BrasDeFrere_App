using System.Text.Json;
using BrasDeFrereApp.Models;

namespace BrasDeFrereApp.Services;

public class JobStorageService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _jobsFilePath;
    private readonly string _catalogFilePath;
    private readonly string _clientsFilePath;
    private readonly SemaphoreSlim _lock = new(1, 1);

    private List<MovingJob>? _cachedJobs;
    private List<FurnitureCatalogItem>? _cachedCatalog;
    private List<Client>? _cachedClients;

    public event EventHandler? DataChanged;

    public JobStorageService()
    {
        var appDataDir = FileSystem.AppDataDirectory;
        _jobsFilePath = Path.Combine(appDataDir, "moving_jobs.json");
        _catalogFilePath = Path.Combine(appDataDir, "furniture_catalog.json");
        _clientsFilePath = Path.Combine(appDataDir, "clients.json");
    }

    // ==================== JOBS ====================

    public async Task<List<MovingJob>> GetJobsAsync()
    {
        await _lock.WaitAsync();
        try
        {
            if (_cachedJobs is not null)
                return _cachedJobs.Select(CloneJob).ToList();

            _cachedJobs = await LoadJobsUnsafeAsync();
            return _cachedJobs.Select(CloneJob).ToList();
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<MovingJob?> GetJobByIdAsync(Guid id)
    {
        var jobs = await GetJobsAsync();
        return jobs.FirstOrDefault(j => j.Id == id);
    }

    public async Task SaveJobAsync(MovingJob job)
    {
        await _lock.WaitAsync();
        try
        {
            _cachedJobs ??= await LoadJobsUnsafeAsync();

            var index = _cachedJobs.FindIndex(j => j.Id == job.Id);
            var copy = CloneJob(job);
            copy.Date = copy.Date.Date;

            if (index >= 0)
                _cachedJobs[index] = copy;
            else
                _cachedJobs.Add(copy);

            await PersistJobsUnsafeAsync();
        }
        finally
        {
            _lock.Release();
        }

        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task DeleteJobAsync(Guid jobId)
    {
        await _lock.WaitAsync();
        try
        {
            _cachedJobs ??= await LoadJobsUnsafeAsync();
            _cachedJobs.RemoveAll(j => j.Id == jobId);
            await PersistJobsUnsafeAsync();
        }
        finally
        {
            _lock.Release();
        }

        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    // ==================== CLIENTS ====================

    public async Task<List<Client>> GetClientsAsync()
    {
        await _lock.WaitAsync();
        try
        {
            _cachedClients ??= await LoadClientsUnsafeAsync();
            return _cachedClients
                .Select(CloneClient)
                .OrderBy(c => c.Name)
                .ToList();
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<Client> SaveClientAsync(Client client)
    {
        Client savedCopy;
        await _lock.WaitAsync();
        try
        {
            _cachedClients ??= await LoadClientsUnsafeAsync();

            var copy = CloneClient(client);
            var index = _cachedClients.FindIndex(c => c.Id == copy.Id);
            if (index >= 0)
            {
                _cachedClients[index] = copy;
            }
            else
            {
                // Si un client avec le même nom et le même courriel/téléphone existe déjà, on le met à jour
                var existingIndex = _cachedClients.FindIndex(c =>
                    string.Equals(c.Name, copy.Name, StringComparison.OrdinalIgnoreCase) &&
                    ((!string.IsNullOrWhiteSpace(copy.Email) && string.Equals(c.Email, copy.Email, StringComparison.OrdinalIgnoreCase)) ||
                     (!string.IsNullOrWhiteSpace(copy.Phone) && string.Equals(c.Phone, copy.Phone, StringComparison.OrdinalIgnoreCase))));

                if (existingIndex >= 0)
                {
                    copy.Id = _cachedClients[existingIndex].Id;
                    _cachedClients[existingIndex] = copy;
                }
                else
                {
                    _cachedClients.Add(copy);
                }
            }

            savedCopy = CloneClient(copy);
            await PersistClientsUnsafeAsync();
        }
        finally
        {
            _lock.Release();
        }

        DataChanged?.Invoke(this, EventArgs.Empty);
        return savedCopy;
    }

    public async Task DeleteClientAsync(Guid clientId)
    {
        await _lock.WaitAsync();
        try
        {
            _cachedClients ??= await LoadClientsUnsafeAsync();
            _cachedClients.RemoveAll(c => c.Id == clientId);
            await PersistClientsUnsafeAsync();
        }
        finally
        {
            _lock.Release();
        }

        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    // ==================== CATALOGUE MEUBLES ====================

    public async Task<List<FurnitureCatalogItem>> GetCatalogAsync()
    {
        await _lock.WaitAsync();
        try
        {
            if (_cachedCatalog is not null)
                return _cachedCatalog.OrderBy(c => c.Name).ToList();

            if (File.Exists(_catalogFilePath))
            {
                var json = await File.ReadAllTextAsync(_catalogFilePath);
                _cachedCatalog = JsonSerializer.Deserialize<List<FurnitureCatalogItem>>(json, JsonOptions)
                                 ?? GetDefaultCatalog();

                if (_cachedCatalog.Count > 0 && _cachedCatalog.All(c => !c.HasDimensions))
                {
                    var defaultsByName = GetDefaultCatalog()
                        .ToDictionary(d => d.Name, StringComparer.OrdinalIgnoreCase);

                    bool updated = false;
                    foreach (var item in _cachedCatalog)
                    {
                        if (defaultsByName.TryGetValue(item.Name, out var def))
                        {
                            item.LengthCm = def.LengthCm;
                            item.WidthCm = def.WidthCm;
                            item.HeightCm = def.HeightCm;
                            updated = true;
                        }
                    }

                    if (updated)
                        await PersistCatalogUnsafeAsync();
                }
            }
            else
            {
                _cachedCatalog = GetDefaultCatalog();
                await PersistCatalogUnsafeAsync();
            }

            return _cachedCatalog.OrderBy(c => c.Name).ToList();
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task SaveCatalogItemAsync(FurnitureCatalogItem item)
    {
        await _lock.WaitAsync();
        try
        {
            _cachedCatalog ??= await LoadCatalogUnsafeAsync();

            var index = _cachedCatalog.FindIndex(c => c.Id == item.Id);
            if (index >= 0)
                _cachedCatalog[index] = item;
            else
                _cachedCatalog.Add(item);

            await PersistCatalogUnsafeAsync();
        }
        finally
        {
            _lock.Release();
        }

        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task DeleteCatalogItemAsync(Guid itemId)
    {
        await _lock.WaitAsync();
        try
        {
            _cachedCatalog ??= await LoadCatalogUnsafeAsync();
            _cachedCatalog.RemoveAll(c => c.Id == itemId);
            await PersistCatalogUnsafeAsync();
        }
        finally
        {
            _lock.Release();
        }

        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    // ==================== PERSISTANCE PRIVÉE ====================

    private async Task<List<MovingJob>> LoadJobsUnsafeAsync()
    {
        if (!File.Exists(_jobsFilePath))
            return new List<MovingJob>();

        var json = await File.ReadAllTextAsync(_jobsFilePath);
        return JsonSerializer.Deserialize<List<MovingJob>>(json, JsonOptions) ?? new List<MovingJob>();
    }

    private async Task PersistJobsUnsafeAsync()
    {
        var json = JsonSerializer.Serialize(_cachedJobs ?? new List<MovingJob>(), JsonOptions);
        await File.WriteAllTextAsync(_jobsFilePath, json);
    }

    private async Task<List<Client>> LoadClientsUnsafeAsync()
    {
        if (!File.Exists(_clientsFilePath))
            return new List<Client>();

        var json = await File.ReadAllTextAsync(_clientsFilePath);
        return JsonSerializer.Deserialize<List<Client>>(json, JsonOptions) ?? new List<Client>();
    }

    private async Task PersistClientsUnsafeAsync()
    {
        var json = JsonSerializer.Serialize(_cachedClients ?? new List<Client>(), JsonOptions);
        await File.WriteAllTextAsync(_clientsFilePath, json);
    }

    private async Task<List<FurnitureCatalogItem>> LoadCatalogUnsafeAsync()
    {
        if (!File.Exists(_catalogFilePath))
            return GetDefaultCatalog();

        var json = await File.ReadAllTextAsync(_catalogFilePath);
        return JsonSerializer.Deserialize<List<FurnitureCatalogItem>>(json, JsonOptions) ?? GetDefaultCatalog();
    }

    private async Task PersistCatalogUnsafeAsync()
    {
        var json = JsonSerializer.Serialize(_cachedCatalog ?? new List<FurnitureCatalogItem>(), JsonOptions);
        await File.WriteAllTextAsync(_catalogFilePath, json);
    }

    private static Client CloneClient(Client source) => new()
    {
        Id = source.Id,
        Name = source.Name,
        Email = source.Email,
        HomeAddress = source.HomeAddress,
        Phone = source.Phone,
        DefaultPickupAddress = source.DefaultPickupAddress,
        DefaultDropoffAddress = source.DefaultDropoffAddress,
        PaymentMethod = source.PaymentMethod
    };

    private static MovingJob CloneJob(MovingJob source) => new()
    {
        Id = source.Id,
        ClientId = source.ClientId,
        Date = source.Date.Date,
        StartTime = source.StartTime,
        ClientName = source.ClientName,
        ClientEmail = source.ClientEmail,
        HomeAddress = source.HomeAddress,
        ClientPhone = source.ClientPhone,
        PickupAddress = source.PickupAddress,
        DropoffAddress = source.DropoffAddress,
        PaymentMethod = source.PaymentMethod,
        Notes = source.Notes,
        InvoiceNumber = source.InvoiceNumber,
        InvoiceDate = source.InvoiceDate,
        TravelFee = source.TravelFee,
        Discount = source.Discount,
        ApplyTaxes = source.ApplyTaxes,
        InvoiceStatus = source.InvoiceStatus,
        FurnitureItems = source.FurnitureItems.Select(f => new JobFurnitureItem
        {
            Id = f.Id,
            Name = f.Name,
            UnitWeightKg = f.UnitWeightKg,
            LengthCm = f.LengthCm,
            WidthCm = f.WidthCm,
            HeightCm = f.HeightCm,
            UnitPrice = f.UnitPrice,
            Quantity = f.Quantity
        }).ToList()
    };

    private static List<FurnitureCatalogItem> GetDefaultCatalog() => new()
    {
        new() { Name = "Réfrigérateur", WeightKg = 90, LengthCm = 80, WidthCm = 75, HeightCm = 175, Price = 75m },
        new() { Name = "Cuisinière", WeightKg = 70, LengthCm = 76, WidthCm = 68, HeightCm = 115, Price = 60m },
        new() { Name = "Laveuse", WeightKg = 75, LengthCm = 68, WidthCm = 72, HeightCm = 98, Price = 55m },
        new() { Name = "Sécheuse", WeightKg = 55, LengthCm = 68, WidthCm = 72, HeightCm = 98, Price = 50m },
        new() { Name = "Sofa 3 places", WeightKg = 80, LengthCm = 215, WidthCm = 90, HeightCm = 85, Price = 70m },
        new() { Name = "Causeuse (2 places)", WeightKg = 55, LengthCm = 155, WidthCm = 90, HeightCm = 85, Price = 50m },
        new() { Name = "Lit Queen (matelas + base)", WeightKg = 70, LengthCm = 203, WidthCm = 152, HeightCm = 55, Price = 65m },
        new() { Name = "Lit King (matelas + base)", WeightKg = 95, LengthCm = 203, WidthCm = 193, HeightCm = 55, Price = 85m },
        new() { Name = "Table de salle à manger", WeightKg = 50, LengthCm = 180, WidthCm = 95, HeightCm = 76, Price = 45m },
        new() { Name = "Commode / Bureau", WeightKg = 60, LengthCm = 140, WidthCm = 50, HeightCm = 85, Price = 50m },
        new() { Name = "Téléviseur", WeightKg = 20, LengthCm = 125, WidthCm = 15, HeightCm = 75, Price = 30m },
        new() { Name = "Boîte standard", WeightKg = 15, LengthCm = 45, WidthCm = 45, HeightCm = 45, Price = 10m },
        new() { Name = "Piano droit", WeightKg = 220, LengthCm = 150, WidthCm = 65, HeightCm = 125, Price = 250m }
    };
}
