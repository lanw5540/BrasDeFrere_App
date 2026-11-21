using System.Text.Json.Serialization;

namespace BrasDeFrereApp.Models;

public class MovingJob
{
    public const decimal TpsRate = 0.05m;
    public const decimal TvqRate = 0.09975m;

    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? ClientId { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public TimeSpan StartTime { get; set; } = new TimeSpan(9, 0, 0);

    // Informations du client
    public string ClientName { get; set; } = string.Empty;
    public string ClientEmail { get; set; } = string.Empty;
    public string HomeAddress { get; set; } = string.Empty;
    public string ClientPhone { get; set; } = string.Empty;

    // Trajet et paiement
    public string PickupAddress { get; set; } = string.Empty;
    public string DropoffAddress { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;

    public string Notes { get; set; } = string.Empty;
    public List<JobFurnitureItem> FurnitureItems { get; set; } = new();

    // Facturation
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime? InvoiceDate { get; set; }
    public decimal TravelFee { get; set; }
    public decimal Discount { get; set; }
    public bool ApplyTaxes { get; set; } = true;
    public string InvoiceStatus { get; set; } = string.Empty;

    // Compatibilité avec l'ancien champ Address s'il existait dans un JSON précédent
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Address
    {
        get => null;
        set
        {
            if (!string.IsNullOrWhiteSpace(value) && string.IsNullOrWhiteSpace(PickupAddress))
                PickupAddress = value;
        }
    }

    [JsonIgnore]
    public double TotalWeightKg => FurnitureItems.Sum(f => f.TotalWeightKg);

    [JsonIgnore]
    public double TotalVolumeM3 => FurnitureItems.Sum(f => f.TotalVolumeM3);

    [JsonIgnore]
    public decimal TotalPrice => FurnitureItems.Sum(f => f.TotalPrice);

    [JsonIgnore]
    public decimal SubtotalBeforeTax => Math.Max(0m, TotalPrice + TravelFee - Discount);

    [JsonIgnore]
    public decimal TpsAmount => ApplyTaxes
        ? Math.Round(SubtotalBeforeTax * TpsRate, 2, MidpointRounding.AwayFromZero)
        : 0m;

    [JsonIgnore]
    public decimal TvqAmount => ApplyTaxes
        ? Math.Round(SubtotalBeforeTax * TvqRate, 2, MidpointRounding.AwayFromZero)
        : 0m;

    [JsonIgnore]
    public decimal GrandTotal => SubtotalBeforeTax + TpsAmount + TvqAmount;

    [JsonIgnore]
    public bool HasInvoice => !string.IsNullOrWhiteSpace(InvoiceNumber);

    [JsonIgnore]
    public bool HasInvoiceStatus => !string.IsNullOrWhiteSpace(InvoiceStatus);

    [JsonIgnore]
    public decimal DisplayedAmount => HasInvoice ? GrandTotal : TotalPrice;

    [JsonIgnore]
    public int TotalFurnitureCount => FurnitureItems.Sum(f => f.Quantity);

    [JsonIgnore]
    public string FormattedTime => $"{StartTime.Hours:D2}h{StartTime.Minutes:D2}";

    [JsonIgnore]
    public string SummaryLine => TotalVolumeM3 > 0
        ? $"{TotalFurnitureCount} meuble{(TotalFurnitureCount > 1 ? "s" : "")} • {TotalWeightKg:0.#} kg • {TotalVolumeM3:0.##} m³"
        : $"{TotalFurnitureCount} meuble{(TotalFurnitureCount > 1 ? "s" : "")} • {TotalWeightKg:0.#} kg";

    [JsonIgnore]
    public string RouteSummary
    {
        get
        {
            bool hasPickup = !string.IsNullOrWhiteSpace(PickupAddress);
            bool hasDropoff = !string.IsNullOrWhiteSpace(DropoffAddress);
            if (hasPickup && hasDropoff) return $"{PickupAddress} → {DropoffAddress}";
            if (hasPickup) return $"Départ : {PickupAddress}";
            if (hasDropoff) return $"Arrivée : {DropoffAddress}";
            if (!string.IsNullOrWhiteSpace(HomeAddress)) return HomeAddress;
            return string.Empty;
        }
    }

    [JsonIgnore]
    public bool HasRouteSummary => !string.IsNullOrWhiteSpace(RouteSummary);

    [JsonIgnore]
    public bool HasPaymentMethod => !string.IsNullOrWhiteSpace(PaymentMethod);

    [JsonIgnore]
    public bool HasPhone => !string.IsNullOrWhiteSpace(ClientPhone);

    public string EnsureInvoiceNumber()
    {
        if (string.IsNullOrWhiteSpace(InvoiceNumber))
        {
            var shortCode = Id.ToString("N")[..4].ToUpperInvariant();
            InvoiceNumber = $"BDF-{Date:yyyyMMdd}-{shortCode}";
        }

        InvoiceDate ??= DateTime.Today;

        if (string.IsNullOrWhiteSpace(InvoiceStatus))
            InvoiceStatus = "Brouillon";

        return InvoiceNumber;
    }
}
