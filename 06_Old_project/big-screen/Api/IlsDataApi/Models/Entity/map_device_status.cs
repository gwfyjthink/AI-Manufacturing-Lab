
namespace Model.Entity
{
    using System;
    using System.Collections.Generic;
    public class map_device_status
    {
        public int id { get; set; }      
        public int normal { get; set; }
        public int exception { get; set; }
        public int interrupt { get; set; }
    }

    public class map_device_status_json
    {
        public int costTime = 0;
        public string requestId = "";
        public string code = "";
        public string message = "";
        public List<map_device_status> data = new List<map_device_status>();

    }
}
