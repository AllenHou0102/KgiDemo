using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using SBLInterestApi.Models;
using SBLInterestApi.Services;

namespace SBLInterestApi.Controllers
{
    [ApiController]
    [Route("api/batches")]
    public class BatchesController : Controller
    {
        private readonly SBLInterestService _service;

        public BatchesController(SBLInterestService service) => _service = service;

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Batch>>> List()
        {
            return Ok(await _service.ListBatch());
        }

        [HttpGet("{id}/logs")]
        public async Task<IActionResult> Logs(string id)
        {
            return Ok(await _service.GetLogs(id));
        }

        [HttpPost("{id}/start")]
        public async Task<IActionResult> Start(string id)
        {
            var batchStatus = await _service.StartCalculation(id);

            if (batchStatus == CalculateStatus.Start)
                return Accepted(new { Batch_ID = id, Message = "已啟動結算" });
            else if (batchStatus == CalculateStatus.NotFound)
                return NotFoundResult(id);
            else if (batchStatus == CalculateStatus.Success)
                return Conflict(new ProblemDetails
                {
                    Status = 409,
                    Title = "禁止重複結算",
                    Detail = $"批次 {id} 已結算成功,不可重複結算"
                });
            else
                return Conflict(new ProblemDetails
                {
                    Status = 409,
                    Title = "處理中",
                    Detail = $"批次 {id} 正在處理中"
                });
        }

        [HttpPost("resetdemo")]
        public async Task<IActionResult> ResetDemo([FromBody] Reset request)
        {
            if (request.BatchIds == null || request.BatchIds.Count == 0)
            {
                return BadRequest(new { Message = "請至少選擇一個批次" });
            }

            await _service.ResetDemoBatches(request.BatchIds);
            return Ok(new { Message = "已重置" });
        }

        private NotFoundObjectResult NotFoundResult(string id)
        {
            var problem = new ProblemDetails
            {
                Status = 404,
                Title = "找不到批次",
                Detail = $"批次 {id} 不存在"
            };

            return NotFound(problem);
        }
    }
}
