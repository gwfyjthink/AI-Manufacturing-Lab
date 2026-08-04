namespace YuanYiDataAPI
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;
    using System.Data.Entity.Spatial;

    public partial class SHILIAN_LOCATION
    {
        public int id { get; set; }

        public int APIid { get; set; }

        [Required]
        public string address { get; set; }

        public double area { get; set; }

        public int city { get; set; }

        public int district { get; set; }

        [Required]
        public string fullAddress { get; set; }

        public double? latitude { get; set; }

        public string locationType { get; set; }

        public double longitude { get; set; }

        [Required]
        public string mainEngineType { get; set; }

        [Required]
        public string name { get; set; }

        public int province { get; set; }

        public int room { get; set; }

        [Required]
        public string systemType { get; set; }

        public int Status { get; set; }

        public DateTime Udt { get; set; }
    }
}
