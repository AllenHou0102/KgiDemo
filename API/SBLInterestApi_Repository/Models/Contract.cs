namespace SBLInterestApi.Models
{
    public class Contract
    {
        public string Contract_ID { get; set; } = "";
        public int Qty { get; set; }
        public decimal Price { get; set; }
        public decimal Fee_Rate { get; set; }
    }
}
