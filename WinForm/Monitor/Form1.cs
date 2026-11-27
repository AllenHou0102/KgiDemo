using System;
using System.Collections.Generic;
using System.Configuration;
using System.Drawing;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Monitor
{
    public partial class Form1 : Form
    {
        private class Batch
        {
            public string Batch_ID { get; set; }
            public decimal Expected_Amt { get; set; }
            public int Process_Status { get; set; }
            public int Progress_Rate { get; set; }
        }

        private class LogEntry
        {
            public string Log_Type { get; set; }
            public string Message { get; set; }
            public string Created_At { get; set; }
        }

        private static readonly Dictionary<int, string> StatusText = new Dictionary<int, string>
        {
            { 0, "待處理" }, { 1, "處理中" }, { 2, "結算成功" }, { 9, "失敗" }
        };

        private readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        private readonly string _apiUrl = ConfigurationManager.AppSettings["ApiUrl"].Trim();
        private List<Batch> _batches = new List<Batch>();
        private string _selectedId;

        public Form1()
        {
            InitializeComponent();

            // 滑鼠停在下拉選單上滾動滾輪時,不要切換批次
            cmbBatch.MouseWheel += (s, e) => ((HandledMouseEventArgs)e).Handled = true;

            // 展開後沒有點選就收起,把顯示文字還原成已選定的批次
            cmbBatch.DropDownClosed += (s, e) =>
            {
                if (_selectedId != null) cmbBatch.SelectedItem = _selectedId;
            };
        }

        private async void Form1_Load(object sender, EventArgs e)
        {
            timer1.Start();          
            await LoadData();
        }

        private async void timer1_Tick(object sender, EventArgs e)
        {
            await LoadData();
        }

        private async void cboBatch_SelectionChangeCommitted(object sender, EventArgs e)
        {
            _selectedId = (string)cmbBatch.SelectedItem;
            await ShowSelected();
        }

        private async Task LoadData()
        {
            try
            {
                string json = await _http.GetStringAsync(_apiUrl);
                _batches = new JavaScriptSerializer().Deserialize<List<Batch>>(json);

                if (!cmbBatch.DroppedDown)
                {
                    foreach (var batch in _batches)
                    {
                        if (!cmbBatch.Items.Contains(batch.Batch_ID)) cmbBatch.Items.Add(batch.Batch_ID);
                    }
                }

                // 第一次載入:預設選第一筆
                if (_selectedId == null && cmbBatch.Items.Count > 0)
                {
                    cmbBatch.SelectedIndex = 0;
                    _selectedId = (string)cmbBatch.SelectedItem;
                }

                await ShowSelected();
                lblMsg.Text = "更新時間 " + DateTime.Now.ToString("HH:mm:ss");
            }
            catch (Exception ex)
            {
                lblMsg.Text = "API 連線失敗:" + ex.Message;
            }
        }

        private async Task ShowSelected()
        {
            var batch = _batches.FirstOrDefault(b => b.Batch_ID == _selectedId);
            if (batch == null) return;

            progressBar1.Value = Math.Max(0, Math.Min(100, batch.Progress_Rate));
            lblPercent.Text = batch.Progress_Rate + "%";
            lblAmount.Text = "預計總額:" + batch.Expected_Amt.ToString("N4");
            lblStatus.Text = "狀態:" + StatusText[batch.Process_Status];

            bool failed = batch.Process_Status == 9;
            BackColor = failed ? Color.Red : SystemColors.Control;   
            txtLog.Visible = failed;
            if (failed)
            {
                txtLog.Text = await GetErrorLogs(batch.Batch_ID);
            }
        }
        private async Task<string> GetErrorLogs(string batchId)
        {
            try
            {
                string url = _apiUrl.TrimEnd('/') + "/" + batchId + "/logs";
                string json = await _http.GetStringAsync(url);
                var logs = new JavaScriptSerializer().Deserialize<List<LogEntry>>(json);

                var lines = logs.Where(l => l.Log_Type == "Error")
                                .Select(l => l.Created_At + "  " + l.Message);
                string text = string.Join(Environment.NewLine, lines);
                return text == "" ? "(尚無錯誤日誌)" : text;
            }
            catch (Exception ex)
            {
                return "讀取日誌失敗:" + ex.Message;
            }
        }
    }
}