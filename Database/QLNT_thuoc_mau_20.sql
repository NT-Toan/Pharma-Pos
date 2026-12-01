-- 20 mặt hàng mẫu cho danh mục đặt thuốc. Giá, tồn kho và hạn dùng là số liệu demo.
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @ThuocMau TABLE (
    MATHUOC VARCHAR(10) PRIMARY KEY,
    TENTHUOC NVARCHAR(100) NOT NULL,
    DONGIA DECIMAL(18, 2) NOT NULL,
    SOLUONG INT NOT NULL,
    MALOAI VARCHAR(10) NOT NULL
);

INSERT INTO @ThuocMau (MATHUOC, TENTHUOC, DONGIA, SOLUONG, MALOAI) VALUES
    ('TH0101', N'Paracetamol 325mg', 18000, 30, 'LT0001'),
    ('TH0102', N'Paracetamol 650mg', 28000, 24, 'LT0001'),
    ('TH0103', N'Ibuprofen 200mg', 32000, 20, 'LT0001'),
    ('TH0104', N'Gel diclofenac 1%', 58000, 16, 'LT0001'),
    ('TH0105', N'Vitamin C 500mg', 45000, 42, 'LT0003'),
    ('TH0106', N'Vitamin D3 1000 IU', 98000, 22, 'LT0003'),
    ('TH0107', N'Vitamin B1 10mg', 26000, 18, 'LT0003'),
    ('TH0108', N'Vitamin B6 25mg', 39000, 20, 'LT0003'),
    ('TH0109', N'Vitamin B12 500mcg', 72000, 26, 'LT0003'),
    ('TH0110', N'Kẽm 10mg', 52000, 28, 'LT0003'),
    ('TH0111', N'Canxi 500mg', 82000, 32, 'LT0003'),
    ('TH0112', N'Magie 250mg', 75000, 20, 'LT0003'),
    ('TH0113', N'Diosmectite 3g', 68000, 24, 'LT0004'),
    ('TH0114', N'Simethicone 80mg', 46000, 18, 'LT0004'),
    ('TH0115', N'Oresol gói pha 200ml', 5000, 64, 'LT0004'),
    ('TH0116', N'Lactulose 10g/15ml', 65000, 20, 'LT0004'),
    ('TH0117', N'Loratadine 10mg', 35000, 30, 'LT0005'),
    ('TH0118', N'Fexofenadine 120mg', 77000, 25, 'LT0005'),
    ('TH0119', N'Acetylcysteine 200mg', 44000, 34, 'LT0005'),
    ('TH0120', N'Nước muối sinh lý 0,9% 10ml', 7000, 60, 'LT0005');

BEGIN TRANSACTION;

IF EXISTS (
    SELECT 1
    FROM @ThuocMau AS mau
    LEFT JOIN dbo.LOAITHUOC AS loai ON loai.MALOAI = mau.MALOAI
    WHERE loai.MALOAI IS NULL
)
    THROW 50001, N'Danh mục chưa có đủ loại thuốc LT0001, LT0003, LT0004 và LT0005.', 1;

IF EXISTS (
    SELECT 1
    FROM @ThuocMau AS mau
    INNER JOIN dbo.THUOC AS thuoc WITH (UPDLOCK, HOLDLOCK) ON thuoc.MATHUOC = mau.MATHUOC
    WHERE thuoc.TENTHUOC <> mau.TENTHUOC OR thuoc.MALOAI <> mau.MALOAI
)
    THROW 50002, N'Mã thuốc mẫu đang được dùng cho thuốc khác.', 1;

INSERT INTO dbo.THUOC (MATHUOC, TENTHUOC, HSD, DONGIA, SOLUONG, MALOAI)
SELECT mau.MATHUOC, mau.TENTHUOC, DATEADD(YEAR, 2, CONVERT(date, GETDATE())),
       mau.DONGIA, mau.SOLUONG, mau.MALOAI
FROM @ThuocMau AS mau
WHERE NOT EXISTS (
    SELECT 1
    FROM dbo.THUOC AS thuoc WITH (UPDLOCK, HOLDLOCK)
    WHERE thuoc.MATHUOC = mau.MATHUOC
);

DECLARE @SoThuocDaThem INT = @@ROWCOUNT;
COMMIT TRANSACTION;

SELECT DB_NAME() AS CoSoDuLieu, @SoThuocDaThem AS SoThuocDaThem,
       COUNT(*) AS SoThuocMauConHanVaConHang
FROM dbo.THUOC AS thuoc
INNER JOIN @ThuocMau AS mau ON thuoc.MATHUOC = mau.MATHUOC
WHERE thuoc.SOLUONG > 0 AND thuoc.HSD >= CONVERT(date, GETDATE());
