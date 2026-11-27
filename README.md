# 借券利息結算引擎與維運同步監控工具

.NET 8 Web API(Dapper + SQL Server)、Vue 3 批次頁面、WinForm 監控程式。

# 功能

- 防重複結算 : 已經結算成功的批次,不能再次啟動,系統會拒絕並提示。
- 金額對帳 : 明細加總與 `Expected_Amt` 差額超過 0.0001 時 Rollback、狀態改 9、寫入錯誤日誌。
- Vue 批次頁 : 顯示清單與進度,結算中按鈕停用。
- WinForm 監控 : 每 5 秒輪詢,狀態 9 時轉紅並顯示錯誤日誌。

# 架構

- API 採分層設計,落實職責分離 : Controller → Service(業務規則、交易) → Repository(所有 SQL)
- Service 依賴 `IBatchRepository`,單元測試可替換成測試用的實作(不需連資料庫)。

# 題目指定(資料表)

- `Interest_Batch`、`Interest_Detail`

# 自行新增(資料表)

- `Interest_Result` : 保存結算總值,供畫面與預計總額比對
- `Interest_Log` : 保存執行與錯誤日誌
- `Contract` : 借券合約,結算時逐筆計算日利息

# 設計理由

- 分層 : Controller 只處理請求與回應,Service 放業務規則與交易,Repository 集中所有 SQL,各層職責單一,也方便單元測試。
- 防重複結算 : 已成功的批次不能再次結算。啟動時以一次 UPDATE 將狀態改為處理中,避免同一批次被同時啟動。
- 對帳與交易 : 明細寫入與對帳在同一交易內,不一致就整批 Rollback。失敗原因寫入 `Interest_Log`,結算總值另存 `Interest_Result`(Rollback 會清掉明細)。
- 非同步 : 結算耗時,API 立即回應,背景分段計算並更新進度,前端與 WinForm 以輪詢取得。
- 效能 : 明細以 SqlBulkCopy 分段寫入;覆蓋索引 `(Batch_ID) INCLUDE (Daily_Interest)` 讓對帳加總只讀該批次,不被其他批次卡住。

# 執行方式

# 環境

.NET 8 SDK、Node.js、SQL Server、Visual Studio

# 步驟

1. 建立資料庫 : SSMS 開啟並執行 `SBLInterest_TestScript.sql`,會建立資料庫、資料表與測試資料。
2. 設定連線字串 : 修改 API 專案 `appsettings.json` 的 `ConnectionStrings:SBLInterest`,改成自己的 SQL Server。
3. 啟動 API : Visual Studio 按 F5,Swagger 可測試 API。
4. 啟動 Vue 前端(使用 Vite) :

   cd frontend
   npm install
   npm run dev

   瀏覽器開啟終端機顯示的網址(http://localhost:5175)。

5. 啟動 WinForm : Visual Studio 開啟 WinForm 專案後按 F5,每 5 秒自動更新進度。

# 連線權限(部署在 IIS 時)

連線字串若使用 Windows 整合驗證,以 Visual Studio F5 執行時使用目前登入的 Windows 帳號,通常不需額外設定。

若部署在 IIS,會以應用程式集區身分連線,出現下列錯誤代表該身分尚未授權:

```
無法開啟登入所要求的資料庫 "SBLInterest"。登入失敗。
使用者 'IIS APPPOOL\DefaultAppPool' 的登入失敗。
```

請以 sysadmin 身分在 SSMS 執行下列語法(應用程式集區名稱不同時請自行替換):

```sql
USE SBLInterest;
GO

IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'IIS APPPOOL\DefaultAppPool')
    CREATE LOGIN [IIS APPPOOL\DefaultAppPool] FROM WINDOWS;

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'IIS APPPOOL\DefaultAppPool')
    CREATE USER [IIS APPPOOL\DefaultAppPool] FOR LOGIN [IIS APPPOOL\DefaultAppPool];

ALTER ROLE db_datareader ADD MEMBER [IIS APPPOOL\DefaultAppPool];
ALTER ROLE db_datawriter ADD MEMBER [IIS APPPOOL\DefaultAppPool];
GRANT EXECUTE TO [IIS APPPOOL\DefaultAppPool];
GO
```

也可改用 SQL 驗證 : 建立 SQL 帳號並授權後,連線字串改為 `Server=...;Database=SBLInterest;User Id=帳號;Password=密碼;TrustServerCertificate=True;`
