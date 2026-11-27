namespace SBLInterestApi.Models
{
    public class Batch
    {
        public string Batch_ID { get; set; } = "";
        public decimal Expected_Amt { get; set; }
        public decimal? Actual_Amt { get; set; }
        public int Process_Status { get; set; }  // 0 待處理、1 處理中、2 成功、9 失敗 
        public int Progress_Rate { get; set; }
    }
}
