using StringAnagramDiscount.Api.Data;
using StringAnagramDiscount.Api.Models;

namespace StringAnagramDiscount.Api.Services;

public sealed record DiscountCalculation(
    string TipeCustomer,       // kanonis: Platinum | Gold | Silver
    int PointReward,
    decimal TotalBelanja,
    decimal PersenDiskon,      // 50 / 25 / 10 / 0
    decimal NominalTambahan,   // 35,50,68,25,34,52,12,27,39, atau 0
    decimal JumlahDiskon,
    decimal TotalBayar);

public interface IDiscountService
{
    DiscountCalculation Calculate(string? tipeCustomer, int? pointReward, decimal? totalBelanja);
    Task<TransaksiDiskon> CalculateAndSaveAsync(
        string? tipeCustomer, int? pointReward, decimal? totalBelanja,
        string? dibuatOleh, CancellationToken cancellationToken = default);
}

public sealed class DiscountService : IDiscountService
{
    private readonly IDiscountRepository _repository;

    public DiscountService(IDiscountRepository repository) => _repository = repository;

    public DiscountCalculation Calculate(string? tipeCustomer, int? pointReward, decimal? totalBelanja)
    {
        string tipe = NormalizeTipe(tipeCustomer); 

        if (pointReward is null)
            throw new ArgumentException("Point Reward wajib diisi.", nameof(pointReward));
        if (pointReward.Value < 0)
            throw new ArgumentException("Point Reward harus bilangan bulat >= 0.", nameof(pointReward));

        if (totalBelanja is null)
            throw new ArgumentException("Total Belanja wajib diisi.", nameof(totalBelanja));
        if (totalBelanja.Value < 0)
            throw new ArgumentException("Total Belanja tidak boleh negatif.", nameof(totalBelanja));

        var (persen, tambahan) = pointReward.Value switch
        {
            < 100 => (0m, 0m),                                   
            >= 100 and <= 300 => tipe switch
            {
                "Platinum" => (50m, 35m),
                "Gold" => (25m, 25m),
                _ => (10m, 12m),                                 // Silver
            },
            >= 301 and <= 500 => tipe switch
            {
                "Platinum" => (50m, 50m),
                "Gold" => (25m, 34m),
                _ => (10m, 27m),
            },
            _ => tipe switch // > 500
            {
                "Platinum" => (50m, 68m),
                "Gold" => (25m, 52m),
                _ => (10m, 39m),
            },
        };

        decimal total = Round2(totalBelanja.Value);
        decimal diskonRaw = Round2(total * persen / 100m + tambahan);
        decimal diskon = Math.Min(diskonRaw, total);            
        decimal bayar = total - diskon;                         // >= 0

        return new DiscountCalculation(tipe, pointReward.Value, total, persen, tambahan, diskon, bayar);
    }

    public async Task<TransaksiDiskon> CalculateAndSaveAsync(
        string? tipeCustomer, int? pointReward, decimal? totalBelanja,
        string? dibuatOleh, CancellationToken cancellationToken = default)
    {
        DiscountCalculation c = Calculate(tipeCustomer, pointReward, totalBelanja);

        var transaksi = new TransaksiDiskon
        {
            TipeCustomer = c.TipeCustomer,
            PointReward = c.PointReward,
            TotalBelanja = c.TotalBelanja,
            PersenDiskon = c.PersenDiskon,
            NominalTambahan = c.NominalTambahan,
            JumlahDiskon = c.JumlahDiskon,
            TotalBayar = c.TotalBayar,
            DibuatOleh = string.IsNullOrWhiteSpace(dibuatOleh) ? null : dibuatOleh.Trim(),
        };

        return await _repository.SaveAsync(transaksi, cancellationToken);
    }

    public static string NormalizeTipe(string? tipeCustomer)
    {
        if (string.IsNullOrWhiteSpace(tipeCustomer))
            throw new ArgumentException("Tipe Customer wajib dipilih.", nameof(tipeCustomer));

        return tipeCustomer.Trim().ToLowerInvariant() switch
        {
            "platinum" => "Platinum",
            "gold" => "Gold",
            "silver" => "Silver",
            _ => throw new ArgumentException(
                $"Tipe Customer '{tipeCustomer}' tidak dikenal. Pilihan: Platinum, Gold, Silver.", 
                nameof(tipeCustomer)),
        };
    }

    private static decimal Round2(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero); 
}
