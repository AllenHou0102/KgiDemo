using Microsoft.Data.SqlClient;
using SBLInterestApi.Models;
using SBLInterestApi.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SBLInterestApi.Tests
{
    public class BatchRepositoryTest : IBatchRepository
    {
        public Batch? BatchToReturn { get; set; }
        public Task<Batch?> GetBatchOne(string batchId) => Task.FromResult(BatchToReturn);
        public Task<bool> SetRunning(string batchId) => Task.FromResult(true);

        public SqlConnection NewConnection() => throw new NotImplementedException();
        public Task<IEnumerable<Batch>> ListBatch() => throw new NotImplementedException();
        public Task<IEnumerable<LogEntry>> GetLogs(string batchId) => throw new NotImplementedException();
        public Task<IEnumerable<Contract>> GetContracts() => throw new NotImplementedException();
        public Task SetProgress(string batchId, int progressPercent) => throw new NotImplementedException();
        public Task SetFailed(string batchId) => throw new NotImplementedException();
        public Task SetActualAmt(string batchId, decimal actualAmt) => throw new NotImplementedException();
        public Task InsertLog(string batchId, string logLevel, string message, Exception? exception) => throw new NotImplementedException();
        public Task ResetBatches(string[] batchIds) => throw new NotImplementedException();
        public Task DeleteDetails(SqlConnection conn, SqlTransaction transaction, string batchId) => throw new NotImplementedException();
        public Task InsertDetails(SqlConnection conn, SqlTransaction transaction, string batchId, List<decimal> interests) => throw new NotImplementedException();
        public Task<decimal> SumDetails(SqlConnection conn, SqlTransaction transaction, string batchId) => throw new NotImplementedException();
        public Task MarkSucceeded(SqlConnection conn, SqlTransaction transaction, string batchId) => throw new NotImplementedException();
    }
}
