
namespace Model.Entity
{
    using System;
    using System.Collections.Generic;
    public class list_device
    {
        public int id { get; set; }     
        public string deviceName { get; set; }
        public int value { get; set; }
    }

    public class list_device_json
    {
        public int costTime = 0;
        public string requestId = "";
        public string code = "";
        public string message = "";
        public List<list_device> data = new List<list_device>();

    }
}
