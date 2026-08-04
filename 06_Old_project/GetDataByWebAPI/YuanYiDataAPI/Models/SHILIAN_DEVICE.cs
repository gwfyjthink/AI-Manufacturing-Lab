namespace YuanYiDataAPI
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;
    using System.Data.Entity.Spatial;

    public partial class SHILIAN_DEVICE
    {
        public int id { get; set; }

        public int locationId { get; set; }

        public int deviceId { get; set; }

        public int deviceTypeId { get; set; }

        public int grssi { get; set; }

        [Required]
        public string msg { get; set; }

        [Required]
        public string name { get; set; }

        public int nrssi { get; set; }

        public int statusUpdateTime { get; set; }

        [Required]
        public string tableName { get; set; }

        public int timeout { get; set; }

        public double value12 { get; set; }

        public double value11 { get; set; }

        public double value10 { get; set; }

        public double value9 { get; set; }

        public double value8 { get; set; }

        public double value7 { get; set; }

        public double value6 { get; set; }

        public double value5 { get; set; }

        public double value4 { get; set; }

        public double value3 { get; set; }

        public double value2 { get; set; }

        public double value1 { get; set; }

        public DateTime Cdt { get; set; }
    }
}
