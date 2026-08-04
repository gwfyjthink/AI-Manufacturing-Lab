
namespace Model.Entity
{
    using System;
    using System.Collections.Generic;
    public class block_contribution
    {
        public int id { get; set; }      
        public string name { get; set; }
        public string value { get; set; }
       
    }

    public class block_contribution_json
    {
        public int costTime = 0;
        public string requestId = "";
        public string code = "";
        public string message = "";
        public List<block_contribution> data = new List<block_contribution>();

    }
}
