
namespace Model.Entity
{
    using System;
    using System.Collections.Generic;
    public class map_company
    {
        public int id { get; set; }      
        public int companyId { get; set; }
        public string companyName { get; set; }
        public decimal power { get; set; }
        public decimal gas { get; set; }
        public decimal water { get; set; }
        public decimal steam { get; set; }
        public decimal longitude { get; set; }
        public decimal latitude { get; set; }

    }

    public class map_company_json
    {
        public int costTime = 0;
        public string requestId = "";
        public string code = "";
        public string message = "";
        public List<map_company> data = new List<map_company>();

    }
}
