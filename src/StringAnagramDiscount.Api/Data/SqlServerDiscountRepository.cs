using Microsoft.Data.SqlClient;
using StringAnagramDiscount.Api.Models;

namespace StringAnagramDiscount.Api.Data;

public sealed class SqlServerDiscountRepository : IDiscountRepository
{
    private readonly string _connectionString;

    public SqlServerDiscountRepository(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Connection string SQL Server tidak boleh kosong.", nameof(connectionString));
        _connectionString = connectionString;
    }

    public string ProviderName => "SqlServer";

    public async Task<TransaksiDiskon> SaveAsync(TransaksiDiskon transaksi, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaksi);

        const int maxAttempts = 5;
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                return await SaveOnceAsync(transaksi, cancellationToken);
            }
            catch (SqlException ex) when (attempt < maxAttempts && IsTransientConcurrencyError(ex))
            {
                await Task.Delay(50 * attempt, cancellationToken);
            }
        }
    }

    private async Task<TransaksiDiskon> SaveOnceAsync(TransaksiDiskon transaksi, CancellationToken cancellationToken)
    {
        DateTime tanggal = DateTime.Today; // tanggal bisnis di server aplikasi (BRD A-03)

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("dbo.usp_SimpanTransaksiDiskon", connection)
        {
            CommandType = System.Data.CommandType.StoredProcedure
        };

        command.Parameters.AddWithValue("@TanggalTransaksi", tanggal);
        command.Parameters.AddWithValue("@TipeCustomer", transaksi.TipeCustomer);
        command.Parameters.AddWithValue("@PointReward", transaksi.PointReward);
        command.Parameters.AddWithValue("@TotalBelanja", transaksi.TotalBelanja);
        command.Parameters.AddWithValue("@PersenDiskon", transaksi.PersenDiskon);
        command.Parameters.AddWithValue("@NominalTambahan", transaksi.NominalTambahan);
        command.Parameters.AddWithValue("@JumlahDiskon", transaksi.JumlahDiskon);
        command.Parameters.AddWithValue("@TotalBayar", transaksi.TotalBayar);
        command.Parameters.AddWithValue("@DibuatOleh", (object?)transaksi.DibuatOleh ?? DBNull.Value);

        var pId = new SqlParameter("@TransaksiID", System.Data.SqlDbType.VarChar, 14)
        { Direction = System.Data.ParameterDirection.Output };
        var pCreated = new SqlParameter("@DibuatPada", System.Data.SqlDbType.DateTime2)
        { Direction = System.Data.ParameterDirection.Output };
        command.Parameters.Add(pId);
        command.Parameters.Add(pCreated);

        await connection.OpenAsync(cancellationToken);
        await command.ExecuteNonQueryAsync(cancellationToken);

        transaksi.TransaksiID = (string)pId.Value;
        transaksi.TanggalTransaksi = tanggal;
        transaksi.DibuatPada = pCreated.Value is DateTime dt ? dt : DateTime.Now;
        return transaksi;
    }

    public async Task<TransaksiDiskon?> GetByIdAsync(string transaksiId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT TransaksiID, TanggalTransaksi, TipeCustomer, PointReward, TotalBelanja,
                   PersenDiskon, NominalTambahan, JumlahDiskon, TotalBayar, DibuatPada, DibuatOleh
            FROM dbo.TransaksiDiskon
            WHERE TransaksiID = @TransaksiID;
            """;

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@TransaksiID", transaksiId);

        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public async Task<IReadOnlyList<TransaksiDiskon>> GetByDateAsync(DateTime tanggal, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT TransaksiID, TanggalTransaksi, TipeCustomer, PointReward, TotalBelanja,
                   PersenDiskon, NominalTambahan, JumlahDiskon, TotalBayar, DibuatPada, DibuatOleh
            FROM dbo.TransaksiDiskon
            WHERE TanggalTransaksi = @TanggalTransaksi
            ORDER BY TransaksiID;
            """;

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@TanggalTransaksi", tanggal.Date);

        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var list = new List<TransaksiDiskon>();
        while (await reader.ReadAsync(cancellationToken))
            list.Add(Map(reader));
        return list;
    }

    private static TransaksiDiskon Map(SqlDataReader r) => new()
    {
        TransaksiID = r.GetString(r.GetOrdinal("TransaksiID")),
        TanggalTransaksi = r.GetFieldValue<DateTime>(r.GetOrdinal("TanggalTransaksi")),
        TipeCustomer = r.GetString(r.GetOrdinal("TipeCustomer")),
        PointReward = r.GetInt32(r.GetOrdinal("PointReward")),
        TotalBelanja = r.GetFieldValue<decimal>(r.GetOrdinal("TotalBelanja")),
        PersenDiskon = r.GetFieldValue<decimal>(r.GetOrdinal("PersenDiskon")),
        NominalTambahan = r.GetFieldValue<decimal>(r.GetOrdinal("NominalTambahan")),
        JumlahDiskon = r.GetFieldValue<decimal>(r.GetOrdinal("JumlahDiskon")),
        TotalBayar = r.GetFieldValue<decimal>(r.GetOrdinal("TotalBayar")),
        DibuatPada = r.GetFieldValue<DateTime>(r.GetOrdinal("DibuatPada")),
        DibuatOleh = r.IsDBNull(r.GetOrdinal("DibuatOleh")) ? null : r.GetString(r.GetOrdinal("DibuatOleh")),
    };

    /// 1205 = deadlock victim; 2601/2627 = unique/PK violation sesaat saat counter dikunci bersamaan.
    private static bool IsTransientConcurrencyError(SqlException ex)
        => ex.Errors.Cast<SqlError>().Any(e => e.Number is 1205 or 2601 or 2627);
}
