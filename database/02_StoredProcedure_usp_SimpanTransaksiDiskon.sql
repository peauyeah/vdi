/* ============================================================================
   BRD v1.0 - FR-03 Perhitungan Diskon
   02_StoredProcedure_usp_SimpanTransaksiDiskon.sql  (SQL Server 2016 SP1+)

   Stored procedure ini adalah satu-satunya jalur penyimpanan transaksi diskon:
     1. Naikkan running number pada CounterTransaksiHarian (MERGE atomik).
     2. Bentuk TransaksiID = yyyyMMdd_NNNNN (BR-21).
     3. INSERT baris TransaksiDiskon.
   Langkah 1-3 berjalan dalam SATU transaksi database sehingga TransaksiID selalu
   unik, termasuk saat banyak request datang bersamaan (BRD §5.5.2, NFR-03).
   Jalankan SETELAH 01_CreateDatabaseAndTables.sql.
   ============================================================================ */

USE DiskonDb;
GO

CREATE OR ALTER PROCEDURE dbo.usp_SimpanTransaksiDiskon
    @TanggalTransaksi DATE,
    @TipeCustomer     VARCHAR(20),
    @PointReward      INT,
    @TotalBelanja     DECIMAL(18,2),
    @PersenDiskon     DECIMAL(5,2),
    @NominalTambahan  DECIMAL(18,2),
    @JumlahDiskon     DECIMAL(18,2),
    @TotalBayar       DECIMAL(18,2),
    @DibuatOleh       VARCHAR(100) = NULL,
    @TransaksiID      VARCHAR(14)  OUTPUT,
    @DibuatPada       DATETIME2(0) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        /* Naikkan counter hari ini - buat barisnya bila hari ini belum ada.
           MERGE bersifat atomik per pernyataan; kunci baris juga diambil lewat
           hint UPDLOCK/HOLDLOCK pada SELECT berikutnya di dalam transaksi ini. */
        MERGE INTO dbo.CounterTransaksiHarian AS target
        USING (SELECT @TanggalTransaksi AS TanggalTransaksi) AS source
           ON target.TanggalTransaksi = source.TanggalTransaksi
        WHEN MATCHED THEN
            UPDATE SET NomorTerakhir = target.NomorTerakhir + 1,
                       DiperbaruiPada = SYSDATETIME()
        WHEN NOT MATCHED THEN
            INSERT (TanggalTransaksi, NomorTerakhir, DiperbaruiPada)
            VALUES (source.TanggalTransaksi, 1, SYSDATETIME());

        DECLARE @NomorTerakhir INT;
        SELECT @NomorTerakhir = NomorTerakhir
        FROM dbo.CounterTransaksiHarian WITH (UPDLOCK, HOLDLOCK)
        WHERE TanggalTransaksi = @TanggalTransaksi;

        IF @NomorTerakhir > 99999
            THROW 50000, N'Running number harian habis (maksimum 99999 transaksi per hari).', 1;

        SET @TransaksiID = FORMAT(@TanggalTransaksi, N'yyyyMMdd') + N'_'
                         + RIGHT(N'00000' + CAST(@NomorTerakhir AS VARCHAR(5)), 5);
        SET @DibuatPada = SYSDATETIME();

        INSERT INTO dbo.TransaksiDiskon
            (TransaksiID, TanggalTransaksi, TipeCustomer, PointReward, TotalBelanja,
             PersenDiskon, NominalTambahan, JumlahDiskon, TotalBayar, DibuatPada, DibuatOleh)
        VALUES
            (@TransaksiID, @TanggalTransaksi, @TipeCustomer, @PointReward, @TotalBelanja,
             @PersenDiskon, @NominalTambahan, @JumlahDiskon, @TotalBayar, @DibuatPada, @DibuatOleh);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END
GO

PRINT N'Stored procedure dbo.usp_SimpanTransaksiDiskon siap.';
GO

/* ----------------------------------------------------------------------------
   Contoh uji manual di SSMS (setelah kedua skrip dijalankan):

   DECLARE @id VARCHAR(14), @tgl DATETIME2(0);
   EXEC dbo.usp_SimpanTransaksiDiskon
        @TanggalTransaksi = CAST(GETDATE() AS DATE),
        @TipeCustomer = 'Platinum', @PointReward = 200, @TotalBelanja = 500,
        @PersenDiskon = 50, @NominalTambahan = 35,
        @JumlahDiskon = 285, @TotalBayar = 215,
        @TransaksiID = @id OUTPUT, @DibuatPada = @tgl OUTPUT;
   SELECT @id AS TransaksiID;  -- contoh hasil: 20261222_00001
   ---------------------------------------------------------------------------- */
