
namespace Model.Entity
{
    using System;
    using System.Collections.Generic;
    public class block_device_energy
    {
        public int id { get; set; }
        public string name { get; set; }      
        public decimal day { get; set; }
        public decimal week { get; set; }
        public decimal month { get; set; }
   
    }

    public class block_device_energy_json
    {
        public int costTime = 0;
        public string requestId = "";
        public string code = "";
        public string message = "";
        public List<block_device_energy> data = new List<block_device_energy>();

    }
}
