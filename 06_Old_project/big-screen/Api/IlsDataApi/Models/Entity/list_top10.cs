
namespace Model.Entity
{
    using System;
    using System.Collections.Generic;
    public class list_top10
    {
        public int id { get; set; }
        public int rank { get; set; } 
        public int companyId { get; set; }
        public string companyName { get; set; }
    }

    public class list_top10_json
    {
        public int costTime = 0;
        public string requestId = "";
        public string code = "";
        public string message = "";
        public List<list_top10> data = new List<list_top10>();

    }
}
