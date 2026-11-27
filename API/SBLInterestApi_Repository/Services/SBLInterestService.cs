using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using SBLInterestApi.Models;
using SBLInterestApi.Repositories;

namespace SBLInterestApi.Services
{

    public enum CalculateStatus { Start, NotFound, Success, Running }

    public class SBLInterestOptions
    {
        public int ChunkSize { get; set; } = 3;
        public int ChunkDelayMs { get; set; } = 500;
    }

    public class SBLInterestService
    {
        private readonly IBatchRepository _repository;
        private readonly SBLInterestOptions _options;

        public SBLInterestService(IBatchRepository repository, IOptions<SBLInterestOptions> options)
        {
            _repository = repository;
            _options = options.Value;
        }
        public Task<IEnumerable<Batch>> ListBatch() => _repository.ListBatch();
        public Task<IEnumerable<LogEntry>> GetLogs(string batchId) => _repository.GetLogs(batchId);      
        public async Task<CalculateStatus> StartCalculation(string batchId)
        {
            var batch = await _repository.GetBatchOne(batchId);

            if (batch == null)
                return CalculateStatus.NotFound;
            if (batch.Process_Status == 2)
                return CalculateStatus.Success;
            if (batch.Process_Status == 1)
                return CalculateStatus.Running;

            if (!await _repository.SetRunning(batchId))
                return CalculateStatus.Running;

            _ = Task.Run(() => RunCalculation(batchId));
            return CalculateStatus.Start;
        }

        public async Task RunCalculation(string batchId)
        {
            using var conn = _repository.NewConnection();
            await conn.OpenAsync();
            var transaction = conn.BeginTransaction();

            try
            {
                var batch = await _repository.GetBatchOne(batchId);
                var contracts = await _repository.GetContracts();
                int totalCount = contracts.Count(); int doneCount;
                List<decimal>? interests; 

                await _repository.DeleteDetails(conn, transaction, batchId);

                for (int start = 0; start < totalCount; start += _options.ChunkSize)
                {
                    interests = contracts.Skip(start).Take(_options.ChunkSize)
                                               .Select(Calculation.DailyInterest).ToList();

                    await _repository.InsertDetails(conn, transaction, batchId, interests);

                    doneCount = Math.Min(start + _options.ChunkSize, totalCount);

                    await _repository.SetProgress(batchId, Math.Min(99, doneCount * 100 / totalCount));

                    await Task.Delay(_options.ChunkDelayMs);
                }

                decimal actualTotal = await _repository.SumDetails(conn, transaction, batchId);

                await _repository.SetActualAmt(batchId, actualTotal);

                if (!Calculation.IsConsistent(actualTotal, batch!.Expected_Amt))
                {
                    transaction.Rollback();    // 對帳不一致:明細全部撤銷
                    await _repository.InsertLog(batchId, "Error",
                        $"對帳失敗: 明細加總 {actualTotal}, 預計總額 {batch.Expected_Amt}, 大於容許誤差 {Calculation.Tolerance},已 Rollback", null);
                    await _repository.SetFailed(batchId);
                    return;
                }

                await _repository.MarkSucceeded(conn, transaction, batchId);
                transaction.Commit();
                await _repository.InsertLog(batchId, "Information", $"結算成功,總額 {actualTotal}", null);
            }
            catch (Exception exception)
            {
                transaction.Rollback();
                await _repository.InsertLog(batchId, "Error", $"結算發生錯誤:{exception.Message}", exception);
                await _repository.SetFailed(batchId);
            }
        }

        public Task ResetDemoBatches(IEnumerable<string> batchIds)
        {
            return _repository.ResetBatches(batchIds.Distinct().ToArray());
        }
    }
}