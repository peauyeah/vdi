namespace StringAnagramDiscount.Api.Models;

public sealed class TransaksiDiskon
{
    public string TransaksiID { get; set; } = "";

    public DateTime TanggalTransaksi { get; set; }
    public string TipeCustomer { get; set; } = "";   // Platinum | Gold | Silver
    public int PointReward { get; set; }
    public decimal TotalBelanja { get; set; }
    public decimal PersenDiskon { get; set; }        // 50 / 25 / 10 / 0
    public decimal NominalTambahan { get; set; }
    public decimal JumlahDiskon { get; set; }
    public decimal TotalBayar { get; set; }
    public DateTime DibuatPada { get; set; }
    public string? DibuatOleh { get; set; }
}
