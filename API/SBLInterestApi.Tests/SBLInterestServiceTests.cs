using Microsoft.Extensions.Options;
using SBLInterestApi.Models;
using SBLInterestApi.Repositories;
using SBLInterestApi.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SBLInterestApi.Tests
{
    public class SBLInterestServiceTests
    {
        private static SBLInterestService CreateService(BatchRepositoryTest repository)
        {
            var option = Options.Create(new SBLInterestOptions());
            return new SBLInterestService(repository, option);
        }

        [Fact]
        public async Task 批次不存在_回傳NotFound()
        {
            var repository = new BatchRepositoryTest { BatchToReturn = null };

            var result = await CreateService(repository).StartCalculation("Y");

            Assert.Equal(CalculateStatus.NotFound, result);
        }

        [Fact]
        public async Task 已成功的批次_禁止重複結算()
        {
            var repository = new BatchRepositoryTest
            { 
                BatchToReturn = new Batch { Batch_ID = "Y", Process_Status = 2 } 
            };

            var result = await CreateService(repository).StartCalculation("Y");

            Assert.Equal(CalculateStatus.Success, result);
        }

        [Fact]
        public async Task 處理中的批次_回傳Running()
        {
            var repository = new BatchRepositoryTest
            {
                BatchToReturn = new Batch { Batch_ID = "Y", Process_Status = 1 }
            };

            var result = await CreateService(repository).StartCalculation("Y");

            Assert.Equal(CalculateStatus.Running, result);
        }
    }
}
