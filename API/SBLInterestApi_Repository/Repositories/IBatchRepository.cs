using Microsoft.Data.SqlClient;
using SBLInterestApi.Models;

namespace SBLInterestApi.Repositories
{
    public interface IBatchRepository
    {
        SqlConnection NewConnection();
        Task SetFailed(string batchId);
        Task ResetBatches(string[] batchIds);
        Task SetActualAmt(string batchId, decimal actualAmt);
        Task SetProgress(string batchId, int progressPercent);
        Task MarkSucceeded(SqlConnection conn, SqlTransaction transaction, string batchId);
        Task InsertLog(string batchId, string logLevel, string message, Exception? exception);
        Task InsertDetails(SqlConnection conn, SqlTransaction transaction, string batchId, List<decimal> interests);
        Task DeleteDetails(SqlConnection conn, SqlTransaction transaction, string batchId);

        Task<bool> SetRunning(string batchId);
        Task<decimal> SumDetails(SqlConnection conn, SqlTransaction transaction, string batchId);
        Task<Batch?> GetBatchOne(string batchId);
        Task<IEnumerable<Batch>> ListBatch();
        Task<IEnumerable<LogEntry>> GetLogs(string batchId);
        Task<IEnumerable<Contract>> GetContracts();
    }
}
