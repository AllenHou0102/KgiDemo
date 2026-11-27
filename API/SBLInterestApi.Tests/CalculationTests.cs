using SBLInterestApi.Models;
using SBLInterestApi.Services;
using System.Collections.Generic;
using System.Linq;

namespace SBLInterestApi.Tests
{
    public class CalculationTests
    {
        [Fact]
        public void 差異超過容許誤差()
        {
            Assert.False(Calculation.IsConsistent(1000.0002m, 1000.0000m));
        }

        [Fact]
        public void 差異剛好等於容許誤差()
        {
            Assert.True(Calculation.IsConsistent(1000.0001m, 1000.0000m));
        }

        [Fact]
        public void 超過容許誤差也視為不一致()
        {
            Assert.False(Calculation.IsConsistent(1000.0000m, 1000.0002m));
        }

        [Fact]
        public void 合約C001_日利息為82點1918()
        {
            var contract = new Contract { Contract_ID = "C001", Qty = 10000, Price = 100.00m, Fee_Rate = 0.030m };

            Assert.Equal(82.1918m, Calculation.DailyInterest(contract));
        }

        [Fact]
        public void 小數第四位_四捨五入()
        {
            var contract = new Contract { Qty = 365, Price = 1m, Fee_Rate = 0.00005m };
           
            decimal interest = Calculation.DailyInterest(contract);

            Assert.Equal(0.0001m, interest);
        }

        [Fact]
        public void 前五筆合約_日利息加總為361點9774()
        {
            var contracts = new List<Contract>
            {
                new Contract { Contract_ID = "C001", Qty = 10000, Price = 100.00m,  Fee_Rate = 0.030m },
                new Contract { Contract_ID = "C002", Qty = 5000,  Price = 250.50m,  Fee_Rate = 0.025m },
                new Contract { Contract_ID = "C003", Qty = 20000, Price = 48.20m,   Fee_Rate = 0.040m },
                new Contract { Contract_ID = "C004", Qty = 800,   Price = 1020.00m, Fee_Rate = 0.018m },
                new Contract { Contract_ID = "C005", Qty = 15000, Price = 33.45m,   Fee_Rate = 0.035m },
            };

            decimal total = contracts.Select(Calculation.DailyInterest).Sum();

            Assert.Equal(361.9774m, total);
        }
    }
}
