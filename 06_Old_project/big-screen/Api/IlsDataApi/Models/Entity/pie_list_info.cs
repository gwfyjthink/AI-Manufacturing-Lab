
namespace Model.Entity
{
    using System.Collections.Generic;

    public class pie_list_info
    {
        public int id { get; set; }
        public string name { get; set; }
        public decimal value { get; set; }
        public int type { get; set; }
      
    }
    public class bar_list_info
    {
        public int id { get; set; }       
        public decimal value { get; set; }
        public int timeScale { get; set; }
        public int type { get; set; }

    }

    public class pie_list_info_json
    {
        public int costTime = 0;
        public string requestId = "";
        public string code = "";
        public string message = "";
        public List<pie_list_info> data = new List<pie_list_info>();


    }
    public class bar_list_info_json
    {
        public int costTime = 0;
        public string requestId = "";
        public string code = "";
        public string message = "";
        public List<bar_list_info> data = new List<bar_list_info>();


    }
}
