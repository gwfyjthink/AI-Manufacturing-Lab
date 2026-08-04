
namespace Model.Entity
{
    using System.Collections.Generic;

    public class list_device_info
    {
        public int id { get; set; }
        public string content { get; set; }
   

    }

  
    public class list_device_info_json
    {
        public int costTime = 0;
        public string requestId = "";
        public string code = "";
        public string message = "";
        public List<list_device_info> data = new List<list_device_info>();

    }
}
