
namespace Model.Entity
{
    using System.Collections.Generic;
    public class chart_device_percent
    {
        public int id { get; set; }
        public int deviceId { get; set; }
        public string deviceName { get; set; }
        public decimal value { get; set; }
        public int companyId { get; set; }
        public string companyName { get; set; }
        public decimal total { get; set; }
        public int timeScale { get; set; }

    }
    public class chart_device_info
    {
        public int id { get; set; }
        public int deviceId { get; set; }
        public string deviceName { get; set; }
        public decimal value { get; set; }
        public int companyId { get; set; }
        public string companyName { get; set; }

    }

    //public class chart_device_data_all
    //{
    //    public List<chart_device_info> data = new List<chart_device_info>();
    //    //public List<chart_device_percent> total = new List<chart_device_percent>();
    //    //public List<chart_device_percent> today = new List<chart_device_percent>();
       

    //}
    public class chart_device_data_json
    {
        public int costTime = 0;
        public string requestId = "";
        public string code = "";
        public string message = "";
        public List<chart_device_info> data = new List<chart_device_info>();

    }
}
