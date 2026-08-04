namespace YuanYiDataAPI
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;
    using System.Data.Entity.Spatial;

    public partial class SHILIAN_DEVICE_LOG
    {
        [Key]
        [Column(Order = 0)]
        public int id { get; set; }

        [Key]
        [Column(Order = 1)]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int locationId { get; set; }

        [Key]
        [Column(Order = 2)]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int deviceId { get; set; }

        [Key]
        [Column(Order = 3)]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int deviceTypeId { get; set; }

        [Key]
        [Column(Order = 4)]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int grssi { get; set; }

        [Key]
        [Column(Order = 5)]
        public string msg { get; set; }

        [Key]
        [Column(Order = 6)]
        public string name { get; set; }

        [Key]
        [Column(Order = 7)]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int nrssi { get; set; }

        [Key]
        [Column(Order = 8)]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int statusUpdateTime { get; set; }

        [Key]
        [Column(Order = 9)]
        public string tableName { get; set; }

        [Key]
        [Column(Order = 10)]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int timeout { get; set; }

        [Key]
        [Column(Order = 11)]
        public double value12 { get; set; }

        [Key]
        [Column(Order = 12)]
        public double value11 { get; set; }

        [Key]
        [Column(Order = 13)]
        public double value10 { get; set; }

        [Key]
        [Column(Order = 14)]
        public double value9 { get; set; }

        [Key]
        [Column(Order = 15)]
        public double value8 { get; set; }

        [Key]
        [Column(Order = 16)]
        public double value7 { get; set; }

        [Key]
        [Column(Order = 17)]
        public double value6 { get; set; }

        [Key]
        [Column(Order = 18)]
        public double value5 { get; set; }

        [Key]
        [Column(Order = 19)]
        public double value4 { get; set; }

        [Key]
        [Column(Order = 20)]
        public double value3 { get; set; }

        [Key]
        [Column(Order = 21)]
        public double value2 { get; set; }

        [Key]
        [Column(Order = 22)]
        public double value1 { get; set; }

        [Key]
        [Column(Order = 23)]
        public DateTime Cdt { get; set; }
    }
}
