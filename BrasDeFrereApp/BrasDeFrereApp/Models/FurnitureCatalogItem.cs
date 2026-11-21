using System.Text.Json.Serialization;

namespace BrasDeFrereApp.Models;

public class FurnitureCatalogItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public double WeightKg { get; set; }
    public double LengthCm { get; set; }
    public double WidthCm { get; set; }
    public double HeightCm { get; set; }
    public decimal Price { get; set; }

    [JsonIgnore]
    public bool HasDimensions => LengthCm > 0 && WidthCm > 0 && HeightCm > 0;

    [JsonIgnore]
    public string DimensionsText => HasDimensions
        ? $"{LengthCm:0.#} × {WidthCm:0.#} × {HeightCm:0.#} cm"
        : string.Empty;

    [JsonIgnore]
    public string CatalogSubtitle => HasDimensions
        ? $"{WeightKg:0.#} kg  •  {DimensionsText}"
        : $"{WeightKg:0.#} kg";

    [JsonIgnore]
    public string DisplaySummary => HasDimensions
        ? $"{Name} ({WeightKg:0.#} kg • {LengthCm:0.#}×{WidthCm:0.#}×{HeightCm:0.#} cm • {Price:0.00} $)"
        : $"{Name} ({WeightKg:0.#} kg • {Price:0.00} $)";
}
