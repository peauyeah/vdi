/* ============================================================================
   BRD v1.0 - FR-03 Perhitungan Diskon
   01_CreateDatabaseAndTables.sql  (SQL Server 2019+ / LocalDB)
   Jalankan file ini di SQL Server Management Studio (SSMS) atau sqlcmd.
   Sekrip bersifat idempotent: aman dijalankan ulang.
   ============================================================================ */

USE master;
GO

IF DB_ID(N'DiskonDb') IS NULL
BEGIN
    CREATE DATABASE DiskonDb;
END
GO

USE DiskonDb;
GO

/* ----------------------------------------------------------------------------
   Tabel CounterTransaksiHarian - running number TransaksiID per hari (BR-21)
   Satu baris = satu hari. NomorTerakhir direset setiap hari baru.
   ---------------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.CounterTransaksiHarian', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CounterTransaksiHarian
    (
        TanggalTransaksi DATE          NOT NULL,
        NomorTerakhir    INT           NOT NULL CONSTRAINT DF_Counter_Nomor DEFAULT 0,
        DiperbaruiPada   DATETIME2(0)  NOT NULL CONSTRAINT DF_Counter_Diperbarui DEFAULT SYSDATETIME(),

        CONSTRAINT PK_CounterTransaksiHarian PRIMARY KEY (TanggalTransaksi),
        CONSTRAINT CK_Counter_Nomor CHECK (NomorTerakhir >= 0 AND NomorTerakhir <= 99999)
    );
END
GO

/* ----------------------------------------------------------------------------
   Tabel TransaksiDiskon - satu baris per perhitungan diskon yang berhasil (BR-20)
   TransaksiID format: yyyyMMdd_00001  (VARCHAR(14) = 8 + 1 + 5)
   ---------------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.TransaksiDiskon', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TransaksiDiskon
    (
        TransaksiID      VARCHAR(14)   NOT NULL,                 -- yyyyMMdd_00001
        TanggalTransaksi DATE          NOT NULL,
        TipeCustomer     VARCHAR(20)   NOT NULL,                 -- Platinum | Gold | Silver
        PointReward      INT           NOT NULL,
        TotalBelanja     DECIMAL(18,2) NOT NULL,
        PersenDiskon     DECIMAL(5,2)  NOT NULL,                 -- 50 / 25 / 10 / 0
        NominalTambahan  DECIMAL(18,2) NOT NULL,                 -- 35,50,68,25,34,52,12,27,39,0
        JumlahDiskon     DECIMAL(18,2) NOT NULL,
        TotalBayar       DECIMAL(18,2) NOT NULL,
        DibuatPada       DATETIME2(0)  NOT NULL CONSTRAINT DF_TransaksiDiskon_DibuatPada DEFAULT SYSDATETIME(),
        DibuatOleh       VARCHAR(100)  NULL,

        CONSTRAINT PK_TransaksiDiskon PRIMARY KEY (TransaksiID),
        CONSTRAINT CK_TransaksiDiskon_Tipe      CHECK (TipeCustomer IN (N'Platinum', N'Gold', N'Silver')),
        CONSTRAINT CK_TransaksiDiskon_Point     CHECK (PointReward >= 0),
        CONSTRAINT CK_TransaksiDiskon_Total     CHECK (TotalBelanja >= 0),
        CONSTRAINT CK_TransaksiDiskon_Persen    CHECK (PersenDiskon IN (0, 10, 25, 50)),
        CONSTRAINT CK_TransaksiDiskon_Tambahan  CHECK (NominalTambahan >= 0),
        CONSTRAINT CK_TransaksiDiskon_Diskon    CHECK (JumlahDiskon >= 0),
        CONSTRAINT CK_TransaksiDiskon_Bayar     CHECK (TotalBayar >= 0),
        CONSTRAINT CK_TransaksiDiskon_MaksDiskon CHECK (JumlahDiskon <= TotalBelanja)  -- BR-16
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TransaksiDiskon_Tanggal' AND object_id = OBJECT_ID(N'dbo.TransaksiDiskon'))
BEGIN
    CREATE INDEX IX_TransaksiDiskon_Tanggal
        ON dbo.TransaksiDiskon (TanggalTransaksi, TransaksiID);
END
GO

PRINT N'Database DiskonDb dan tabel TransaksiDiskon/CounterTransaksiHarian siap.';
GO
