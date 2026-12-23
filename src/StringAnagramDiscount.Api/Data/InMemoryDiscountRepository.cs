using System.Collections.Concurrent;
using StringAnagramDiscount.Api.Models;

namespace StringAnagramDiscount.Api.Data;

public sealed class InMemoryDiscountRepository : IDiscountRepository
{
    private readonly ConcurrentDictionary<string, TransaksiDiskon> _byId = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<DateTime, int> _counters = new();
    private readonly object _lock = new();
    private readonly Func<DateTime> _clock;

    /// <param name="clock">Jam sistem (dapat diganti dalam pengujian dengan tanggal tetap).</param>
    public InMemoryDiscountRepository(Func<DateTime>? clock = null)
        => _clock = clock ?? (() => DateTime.Now);

    public string ProviderName => "InMemory";

    public Task<TransaksiDiskon> SaveAsync(TransaksiDiskon transaksi, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaksi);

        lock (_lock) // penomoran harus serial agar tidak ada nomor ganda
        {
            DateTime now = _clock();
            DateTime tanggal = now.Date;

            int nomor = _counters.GetValueOrDefault(tanggal) + 1;
            if (nomor > 99999)
                throw new InvalidOperationException(
                    "Running number harian habis (maksimum 99999 transaksi per hari, format 5 digit).");
            _counters[tanggal] = nomor;

            transaksi.TransaksiID = $"{tanggal:yyyyMMdd}_{nomor:00000}"; 
            transaksi.TanggalTransaksi = tanggal;
            transaksi.DibuatPada = now;

            _byId[transaksi.TransaksiID] = Clone(transaksi);
            return Task.FromResult(Clone(transaksi));
        }
    }

    public Task<TransaksiDiskon?> GetByIdAsync(string transaksiId, CancellationToken cancellationToken = default)
        => Task.FromResult(_byId.TryGetValue(transaksiId ?? "", out var t) ? Clone(t) : null);

    public Task<IReadOnlyList<TransaksiDiskon>> GetByDateAsync(DateTime tanggal, CancellationToken cancellationToken = default)
    {
        var result = _byId.Values
            .Where(t => t.TanggalTransaksi == tanggal.Date)
            .OrderBy(t => t.TransaksiID, StringComparer.Ordinal)
            .Select(Clone)
            .ToList();
        return Task.FromResult<IReadOnlyList<TransaksiDiskon>>(result);
    }

    private static TransaksiDiskon Clone(TransaksiDiskon t) => new()
    {
        TransaksiID = t.TransaksiID,
        TanggalTransaksi = t.TanggalTransaksi,
        TipeCustomer = t.TipeCustomer,
        PointReward = t.PointReward,
        TotalBelanja = t.TotalBelanja,
        PersenDiskon = t.PersenDiskon,
        NominalTambahan = t.NominalTambahan,
        JumlahDiskon = t.JumlahDiskon,
        TotalBayar = t.TotalBayar,
        DibuatPada = t.DibuatPada,
        DibuatOleh = t.DibuatOleh,
    };
}
