-- 題目三:借券利息結算引擎 — 測試資料庫腳本

IF DB_ID(N'SBLInterest') IS NULL
    CREATE DATABASE SBLInterest;
GO

USE SBLInterest;
GO

DROP TABLE IF EXISTS dbo.Interest_Result;
DROP TABLE IF EXISTS dbo.Interest_Detail;
DROP TABLE IF EXISTS dbo.Interest_Log;
DROP TABLE IF EXISTS dbo.Interest_Batch;
DROP TABLE IF EXISTS dbo.Contract;
GO

-- 結算批次
CREATE TABLE dbo.Interest_Batch (
    Batch_ID        VARCHAR(20)   NOT NULL PRIMARY KEY,
    Expected_Amt    DECIMAL(18,4) NOT NULL,                 -- 預計總額
    Process_Status  INT           NOT NULL DEFAULT 0,       -- 0待處理 1處理中 2成功 9失敗
    Progress_Rate   INT           NOT NULL DEFAULT 0        -- 進度 0~100
);

-- 利息明細
CREATE TABLE dbo.Interest_Detail (
    Detail_ID       INT IDENTITY(1,1) PRIMARY KEY,
    Batch_ID        VARCHAR(20)   NOT NULL REFERENCES dbo.Interest_Batch(Batch_ID),
    Daily_Interest  DECIMAL(18,4) NOT NULL
);


CREATE NONCLUSTERED INDEX IX_Interest_Detail_Batch_ID
    ON dbo.Interest_Detail (Batch_ID) INCLUDE (Daily_Interest);

-- 結算總值(明細加總)
CREATE TABLE dbo.Interest_Result (
    Batch_ID    VARCHAR(20)   NOT NULL PRIMARY KEY REFERENCES dbo.Interest_Batch(Batch_ID),
    Actual_Amt  DECIMAL(18,4) NOT NULL
);

-- 借券合約
CREATE TABLE dbo.Contract (
    Contract_ID  VARCHAR(10)   NOT NULL PRIMARY KEY,
    Qty          INT           NOT NULL,                    -- 借券股數
    Price        DECIMAL(18,4) NOT NULL,                    -- 價格
    Fee_Rate     DECIMAL(9,6)  NOT NULL                     -- 年費率
);
GO

-- 錯誤與執行日誌
CREATE TABLE dbo.Interest_Log (
    Log_ID            BIGINT IDENTITY(1,1) PRIMARY KEY,
    Batch_ID          VARCHAR(20)   NULL,
    Log_Type          VARCHAR(20)   NOT NULL,
    Message           NVARCHAR(500) NOT NULL,
    Exception_Detail  NVARCHAR(MAX) NULL,
    Created_At        DATETIME2(3)  NOT NULL DEFAULT SYSDATETIME()
);

-- 合約資料模擬50筆，讓分段進度更明顯
INSERT INTO dbo.Contract (Contract_ID, Qty, Price, Fee_Rate) VALUES
('C001', 10000,   100.00, 0.030),
('C002',  5000,   250.50, 0.025),
('C003', 20000,    48.20, 0.040),
('C004',   800,  1020.00, 0.018),
('C005', 15000,    33.45, 0.035),
('C006',  1600,    42.50, 0.025),
('C007',  1700,    46.25, 0.030),
('C008',  1800,    50.00, 0.035),
('C009',  1900,    53.75, 0.040),
('C010',  2000,    57.50, 0.020),
('C011',  2100,    61.25, 0.025),
('C012',  2200,    65.00, 0.030),
('C013',  2300,    68.75, 0.035),
('C014',  2400,    72.50, 0.040),
('C015',  2500,    76.25, 0.020),
('C016',  2600,    80.00, 0.025),
('C017',  2700,    83.75, 0.030),
('C018',  2800,    87.50, 0.035),
('C019',  2900,    91.25, 0.040),
('C020',  3000,    95.00, 0.020),
('C021',  3100,    98.75, 0.025),
('C022',  3200,   102.50, 0.030),
('C023',  3300,   106.25, 0.035),
('C024',  3400,   110.00, 0.040),
('C025',  3500,   113.75, 0.020),
('C026',  3600,   117.50, 0.025),
('C027',  3700,   121.25, 0.030),
('C028',  3800,   125.00, 0.035),
('C029',  3900,   128.75, 0.040),
('C030',  4000,   132.50, 0.020),
('C031',  4100,   136.25, 0.025),
('C032',  4200,   140.00, 0.030),
('C033',  4300,   143.75, 0.035),
('C034',  4400,   147.50, 0.040),
('C035',  4500,   151.25, 0.020),
('C036',  4600,   155.00, 0.025),
('C037',  4700,   158.75, 0.030),
('C038',  4800,   162.50, 0.035),
('C039',  4900,   166.25, 0.040),
('C040',  5000,   170.00, 0.020),
('C041',  5100,   173.75, 0.025),
('C042',  5200,   177.50, 0.030),
('C043',  5300,   181.25, 0.035),
('C044',  5400,   185.00, 0.040),
('C045',  5500,   188.75, 0.020),
('C046',  5600,   192.50, 0.025),
('C047',  5700,   196.25, 0.030),
('C048',  5800,   200.00, 0.035),
('C049',  5900,   203.75, 0.040),
('C050',  6000,   207.50, 0.020);
GO

-- 合約日利息總額(每筆先四捨五入到 4 位再加總),作為批次預計總額
DECLARE @total DECIMAL(18,4) =
    (SELECT SUM(ROUND(CAST(Qty AS DECIMAL(18,4)) * Price * Fee_Rate / 365, 4))
     FROM dbo.Contract);

INSERT INTO dbo.Interest_Batch (Batch_ID, Expected_Amt, Process_Status, Progress_Rate) VALUES
('20260424_INT', @total,          2, 100),   -- 已成功
('20260425_INT', @total,          0, 0),     -- 待處理:應成功
('20260426_INT', @total + 0.0226, 0, 0),     -- 預計總額差 0.0226:應失敗並 Rollback,狀態變 9
('20260427_INT', @total + 0.0001, 0, 0),     -- 差異剛好 0.0001:不大於門檻,應成功
('20260428_INT', @total + 0.0002, 0, 0);     -- 差異 0.0002:應失敗

INSERT INTO dbo.Interest_Detail (Batch_ID, Daily_Interest)
SELECT '20260424_INT',
       ROUND(CAST(Qty AS DECIMAL(18,4)) * Price * Fee_Rate / 365, 4)
FROM dbo.Contract
ORDER BY Contract_ID;

-- 已成功的批次,先帶入結算總值
INSERT INTO dbo.Interest_Result (Batch_ID, Actual_Amt)
VALUES ('20260424_INT', @total);
GO