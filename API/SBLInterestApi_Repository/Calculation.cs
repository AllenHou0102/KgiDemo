using SBLInterestApi.Models;

namespace SBLInterestApi
{
    public static class Calculation
    {
        public const decimal Tolerance = 0.0001m;

        public static decimal DailyInterest(Contract contract)
                   => Math.Round(contract.Qty * contract.Price * contract.Fee_Rate / 365m, 4, MidpointRounding.AwayFromZero);

        public static bool IsConsistent(decimal actual, decimal expected)
        {
            decimal difference = Math.Abs(actual - expected);   

            if (difference <= Tolerance) 
                return true;                                   
            else
                return false;                                   
        }
    }
}
