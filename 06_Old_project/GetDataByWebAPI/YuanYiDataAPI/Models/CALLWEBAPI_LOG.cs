namespace YuanYiDataAPI
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;
    using System.Data.Entity.Spatial;

    public partial class CALLWEBAPI_LOG
    {
        public int id { get; set; }

        [Required]
        [StringLength(500)]
        public string Type { get; set; }

        [Required]
        public string ResponseString { get; set; }

        public DateTime Cdt { get; set; }
    }
}
