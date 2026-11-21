using System.Text.Json.Serialization;

namespace BrasDeFrereApp.Models;

public class Client
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string HomeAddress { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string DefaultPickupAddress { get; set; } = string.Empty;
    public string DefaultDropoffAddress { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;

    [JsonIgnore]
    public string DisplaySummary => !string.IsNullOrWhiteSpace(Phone)
        ? $"{Name} ({Phone})"
        : Name;

    [JsonIgnore]
    public string ContactLine
    {
        get
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(Phone)) parts.Add(Phone);
            if (!string.IsNullOrWhiteSpace(Email)) parts.Add(Email);
            return string.Join("  •  ", parts);
        }
    }

    [JsonIgnore]
    public bool HasContactLine => !string.IsNullOrWhiteSpace(ContactLine);

    [JsonIgnore]
    public bool HasHomeAddress => !string.IsNullOrWhiteSpace(HomeAddress);

    [JsonIgnore]
    public bool HasPaymentMethod => !string.IsNullOrWhiteSpace(PaymentMethod);

    [JsonIgnore]
    public string RouteLine
    {
        get
        {
            bool hasPickup = !string.IsNullOrWhiteSpace(DefaultPickupAddress);
            bool hasDropoff = !string.IsNullOrWhiteSpace(DefaultDropoffAddress);
            if (hasPickup && hasDropoff) return $"{DefaultPickupAddress} → {DefaultDropoffAddress}";
            if (hasPickup) return $"Départ : {DefaultPickupAddress}";
            if (hasDropoff) return $"Arrivée : {DefaultDropoffAddress}";
            return string.Empty;
        }
    }

    [JsonIgnore]
    public bool HasRouteLine => !string.IsNullOrWhiteSpace(RouteLine);
}
