
namespace Model.Entity
{
    using System;
    using System.Collections.Generic;
    public class map_text_lable
    {
        public int id { get; set; }      
        public string name { get; set; }
        public decimal value { get; set; }
       
    }

    public class map_text_lable_json
    {
        public int costTime = 0;
        public string requestId = "";
        public string code = "";
        public string message = "";
        public List<map_text_lable> data = new List<map_text_lable>();

    }
}
