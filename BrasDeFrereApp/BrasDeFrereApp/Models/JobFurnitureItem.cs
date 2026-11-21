using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace BrasDeFrereApp.Models;

public class JobFurnitureItem : INotifyPropertyChanged
{
    private string _name = string.Empty;
    private double _unitWeightKg;
    private double _lengthCm;
    private double _widthCm;
    private double _heightCm;
    private decimal _unitPrice;
    private int _quantity = 1;

    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name
    {
        get => _name;
        set
        {
            if (_name != value)
            {
                _name = value;
                OnPropertyChanged();
            }
        }
    }

    public double UnitWeightKg
    {
        get => _unitWeightKg;
        set
        {
            if (Math.Abs(_unitWeightKg - value) > 0.0001)
            {
                _unitWeightKg = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(TotalWeightKg));
                OnPropertyChanged(nameof(DetailsText));
            }
        }
    }

    public double LengthCm
    {
        get => _lengthCm;
        set
        {
            if (Math.Abs(_lengthCm - value) > 0.0001)
            {
                _lengthCm = value;
                NotifyDimensionsChanged();
            }
        }
    }

    public double WidthCm
    {
        get => _widthCm;
        set
        {
            if (Math.Abs(_widthCm - value) > 0.0001)
            {
                _widthCm = value;
                NotifyDimensionsChanged();
            }
        }
    }

    public double HeightCm
    {
        get => _heightCm;
        set
        {
            if (Math.Abs(_heightCm - value) > 0.0001)
            {
                _heightCm = value;
                NotifyDimensionsChanged();
            }
        }
    }

    public decimal UnitPrice
    {
        get => _unitPrice;
        set
        {
            if (_unitPrice != value)
            {
                _unitPrice = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(TotalPrice));
                OnPropertyChanged(nameof(DetailsText));
            }
        }
    }

    public int Quantity
    {
        get => _quantity;
        set
        {
            var clamped = Math.Max(1, value);
            if (_quantity != clamped)
            {
                _quantity = clamped;
                OnPropertyChanged();
                OnPropertyChanged(nameof(TotalWeightKg));
                OnPropertyChanged(nameof(TotalVolumeM3));
                OnPropertyChanged(nameof(TotalPrice));
                OnPropertyChanged(nameof(DetailsText));
                OnPropertyChanged(nameof(DimensionsDisplay));
            }
        }
    }

    [JsonIgnore]
    public double TotalWeightKg => UnitWeightKg * Quantity;

    [JsonIgnore]
    public bool HasDimensions => LengthCm > 0 && WidthCm > 0 && HeightCm > 0;

    [JsonIgnore]
    public double UnitVolumeM3 => HasDimensions ? (LengthCm * WidthCm * HeightCm) / 1_000_000.0 : 0;

    [JsonIgnore]
    public double TotalVolumeM3 => UnitVolumeM3 * Quantity;

    [JsonIgnore]
    public string DimensionsDisplay => HasDimensions
        ? $"Dim. : {LengthCm:0.#} × {WidthCm:0.#} × {HeightCm:0.#} cm ({TotalVolumeM3:0.##} m³)"
        : string.Empty;

    [JsonIgnore]
    public decimal TotalPrice => UnitPrice * Quantity;

    [JsonIgnore]
    public string DetailsText => $"{UnitWeightKg:0.#} kg × {Quantity} = {TotalWeightKg:0.#} kg  •  {UnitPrice:0.00} $/u";

    private void NotifyDimensionsChanged()
    {
        OnPropertyChanged(nameof(LengthCm));
        OnPropertyChanged(nameof(WidthCm));
        OnPropertyChanged(nameof(HeightCm));
        OnPropertyChanged(nameof(HasDimensions));
        OnPropertyChanged(nameof(UnitVolumeM3));
        OnPropertyChanged(nameof(TotalVolumeM3));
        OnPropertyChanged(nameof(DimensionsDisplay));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
