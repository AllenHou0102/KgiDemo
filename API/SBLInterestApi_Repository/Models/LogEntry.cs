namespace SBLInterestApi.Models
{
    public class LogEntry
    {
        public string Log_Type { get; set; } = "";
        public string Message { get; set; } = "";
        public DateTime Created_At { get; set; }
    }
}
