
namespace Model.Entity
{
    using System;
    using System.Collections.Generic;
    public class list_device_alarm_info
    {
        public int id { get; set; }
        public DateTime? startDate { get; set; } 
        public DateTime? endDate { get; set; }
        public string status { get; set; }
        public string content { get; set; }
    }
    public class list_device_alarm_customInfo
    {
        public int id { get; set; }
        public string startDate { get; set; }
        public string endDate { get; set; }
        public string status { get; set; }
        public string content { get; set; }
    }
    public class list_device_alarm_info_json
    {
        public int costTime = 0;
        public string requestId = "";
        public string code = "";
        public string message = "";
        public List<list_device_alarm_customInfo> data = new List<list_device_alarm_customInfo>();

    }
}
