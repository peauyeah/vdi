using StringAnagramDiscount.Api.Models;

namespace StringAnagramDiscount.Api.Data;

public interface IDiscountRepository
{
    string ProviderName { get; }

    Task<TransaksiDiskon> SaveAsync(TransaksiDiskon transaksi, CancellationToken cancellationToken = default);

    Task<TransaksiDiskon?> GetByIdAsync(string transaksiId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TransaksiDiskon>> GetByDateAsync(DateTime tanggal, CancellationToken cancellationToken = default);
}
