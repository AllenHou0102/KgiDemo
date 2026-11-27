using Dapper;
using Microsoft.Data.SqlClient;
using SBLInterestApi.Models;
using System.Data;

namespace SBLInterestApi.Repositories
{
    public class BatchRepository : IBatchRepository
    {
        private readonly string _conStr;
        public SqlConnection NewConnection() => new SqlConnection(_conStr);

        public BatchRepository(IConfiguration configuration)
        {
            _conStr = configuration.GetConnectionString("SBLInterest") ?? throw new InvalidOperationException("找不到連線字串 SBLInterest");
        }

        public async Task<IEnumerable<Contract>> GetContracts()
        {
            string SqlStr = @"SELECT Contract_ID, Qty, Price, Fee_Rate
                              FROM dbo.Contract
                              ORDER BY Contract_ID";

            using var conn = NewConnection();
            return await conn.QueryAsync<Contract>(SqlStr);
        }

        public async Task DeleteDetails(SqlConnection conn, SqlTransaction transaction, string batchId)
        {
            string SqlStr = @"DELETE FROM dbo.Interest_Detail
                              WHERE Batch_ID = @batchId";

            await conn.ExecuteAsync(SqlStr, new { batchId }, transaction);
        }

        public async Task<IEnumerable<Batch>> ListBatch()
        {
            string SqlStr = @"SELECT b.Batch_ID, Expected_Amt, Process_Status, Progress_Rate, Actual_Amt
                              FROM dbo.Interest_Batch b
                              LEFT JOIN dbo.Interest_Result r ON r.Batch_ID = b.Batch_ID
                              ORDER BY b.Batch_ID";

            using var conn = NewConnection();
            return await conn.QueryAsync<Batch>(SqlStr);
        }

        public async Task<Batch?> GetBatchOne(string batchId)
        {
            string SqlStr = @"SELECT Batch_ID, Expected_Amt, Process_Status, Progress_Rate
                              FROM dbo.Interest_Batch
                              WHERE Batch_ID = @batchId";

            using var conn = NewConnection();
            return await conn.QuerySingleOrDefaultAsync<Batch>(SqlStr, new { batchId });
        }

        public async Task<IEnumerable<LogEntry>> GetLogs(string batchId)
        {
            string SqlStr = @"SELECT TOP 50 Log_Type, Message, Created_At
                              FROM dbo.Interest_Log
                              WHERE Batch_ID = @batchId
                              ORDER BY Log_ID DESC";

            using var conn = NewConnection();
            return await conn.QueryAsync<LogEntry>(SqlStr, new { batchId });
        }

        public async Task<bool> SetRunning(string batchId)
        {
            string SqlStr = @"UPDATE dbo.Interest_Batch
                              SET Process_Status = 1,
                                  Progress_Rate = 0
                              WHERE Batch_ID = @batchId
                                AND (Process_Status = 0 OR Process_Status = 9)";

            using var conn = NewConnection();
            int affectedRows = await conn.ExecuteAsync(SqlStr, new { batchId });
            return affectedRows > 0;
        }

        public async Task SetActualAmt(string batchId, decimal actualAmt)
        {
            string SqlStr = @"DELETE FROM dbo.Interest_Result WHERE Batch_ID = @batchId;
                      INSERT INTO dbo.Interest_Result (Batch_ID, Actual_Amt)
                      VALUES (@batchId, @actualAmt);";

            using var conn = NewConnection();
            await conn.ExecuteAsync(SqlStr, new { batchId, actualAmt });
        }

        public async Task SetProgress(string batchId, int progressPercent)
        {
            string SqlStr = @"UPDATE dbo.Interest_Batch
                              SET Progress_Rate = @progressPercent
                              WHERE Batch_ID = @batchId
                                AND Process_Status = 1";

            using var conn = NewConnection();
            await conn.ExecuteAsync(SqlStr, new { batchId, progressPercent });
        }

        public async Task SetFailed(string batchId)
        {
            string SqlStr = @"UPDATE dbo.Interest_Batch
                              SET Process_Status = 9
                              WHERE Batch_ID = @batchId";

            using var conn = NewConnection();
            await conn.ExecuteAsync(SqlStr, new { batchId });
        }

        public async Task InsertLog(string batchId, string logLevel, string message, Exception? exception)
        {
            if (message.Length > 500)
                message = message.Substring(0, 500);

            string SqlStr = @"INSERT INTO dbo.Interest_Log (Batch_ID, Log_Type, Message, Exception_Detail)
                              VALUES (@batchId, @logLevel, @message, @exceptionDetail)";

            using var conn = NewConnection();
            await conn.ExecuteAsync(SqlStr, new { batchId, logLevel, message, exceptionDetail = exception?.ToString() });
        }


        public async Task ResetBatches(string[] batchIds)
        {
            string SqlStr;

            using var conn = NewConnection();
            await conn.OpenAsync();
            var transaction = conn.BeginTransaction();

            SqlStr = @"DELETE FROM dbo.Interest_Detail
                       WHERE Batch_ID IN @batchIds";
            await conn.ExecuteAsync(SqlStr, new { batchIds }, transaction);

            SqlStr = @"DELETE FROM dbo.Interest_Log
                       WHERE Batch_ID IN @batchIds";
            await conn.ExecuteAsync(SqlStr, new { batchIds }, transaction);

            SqlStr = @"DELETE FROM dbo.Interest_Result
                       WHERE Batch_ID IN @batchIds";
            await conn.ExecuteAsync(SqlStr, new { batchIds }, transaction);


            SqlStr = @"UPDATE dbo.Interest_Batch
                       SET Process_Status = 0,
                           Progress_Rate = 0
                       WHERE Batch_ID IN @batchIds";
            await conn.ExecuteAsync(SqlStr, new { batchIds }, transaction);

            transaction.Commit();
        }

        public async Task InsertDetails(SqlConnection conn, SqlTransaction transaction, string batchId, List<decimal> interests)
        {
            var table = new DataTable();
            table.Columns.Add("Batch_ID", typeof(string));
            table.Columns.Add("Daily_Interest", typeof(decimal));

            foreach (var interest in interests)
                table.Rows.Add(batchId, interest);

            using var bulk = new SqlBulkCopy(conn, SqlBulkCopyOptions.Default, transaction)
            {
                DestinationTableName = "dbo.Interest_Detail"
            };
            bulk.ColumnMappings.Add("Batch_ID", "Batch_ID");
            bulk.ColumnMappings.Add("Daily_Interest", "Daily_Interest");

            await bulk.WriteToServerAsync(table);
        }

        public async Task<decimal> SumDetails(SqlConnection conn, SqlTransaction transaction, string batchId)
        {
            string SqlStr = @"SELECT ISNULL(SUM(Daily_Interest), 0)
                              FROM dbo.Interest_Detail
                              WHERE Batch_ID = @batchId";

            return await conn.ExecuteScalarAsync<decimal>(SqlStr, new { batchId }, transaction);
        }

        public async Task MarkSucceeded(SqlConnection conn, SqlTransaction transaction, string batchId)
        {
            string SqlStr = @"UPDATE dbo.Interest_Batch
                              SET Process_Status = 2,
                                  Progress_Rate = 100
                              WHERE Batch_ID = @batchId";

            await conn.ExecuteAsync(SqlStr, new { batchId }, transaction);
        }
    }
}
