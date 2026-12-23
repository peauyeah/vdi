using System.Text.Json.Serialization;

namespace StringAnagramDiscount.Api.Models;

// ---------- FR-01 ----------
public sealed record StringTransformRequest(string? Input);
public sealed record StringTransformResponse(string Input, string Output);

// ---------- FR-02 ----------
public sealed record AnagramCheckRequest(
    List<string?>? FirstWords,
    List<string?>? SecondWords);

public sealed record AnagramCheckResponse(
    IReadOnlyList<int> Results,
    string ResultString);

// ---------- FR-03 ----------
/// <summary>Field nullable agar field yang hilang dapat dibedakan dari nilai 0 dan divalidasi dengan benar.</summary>
public sealed record DiscountCalculateRequest(
    string? TipeCustomer,
    int? PointReward,
    decimal? TotalBelanja,
    string? DibuatOleh = null);

public sealed record DiscountResponse(
    [property: JsonPropertyName("transaksiId")] string TransaksiId,
    [property: JsonPropertyName("tanggalTransaksi")] string TanggalTransaksi,
    [property: JsonPropertyName("tipeCustomer")] string TipeCustomer,
    [property: JsonPropertyName("pointReward")] int PointReward,
    [property: JsonPropertyName("totalBelanja")] decimal TotalBelanja,
    [property: JsonPropertyName("persenDiskon")] decimal PersenDiskon,
    [property: JsonPropertyName("nominalTambahan")] decimal NominalTambahan,
    [property: JsonPropertyName("jumlahDiskon")] decimal JumlahDiskon,
    [property: JsonPropertyName("totalBayar")] decimal TotalBayar,
    [property: JsonPropertyName("dibuatPada")] DateTime DibuatPada,
    [property: JsonPropertyName("dibuatOleh")] string? DibuatOleh)
{
    public static DiscountResponse From(TransaksiDiskon t) => new(
        t.TransaksiID,
        t.TanggalTransaksi.ToString("yyyy-MM-dd"),
        t.TipeCustomer,
        t.PointReward,
        t.TotalBelanja,
        t.PersenDiskon,
        t.NominalTambahan,
        t.JumlahDiskon,
        t.TotalBayar,
        t.DibuatPada,
        t.DibuatOleh);
}

// ---------- Error (BRD §4.2.1) ----------
public sealed record ErrorResponse(
    string Error,
    string Message,
    Dictionary<string, string>? Fields = null);
