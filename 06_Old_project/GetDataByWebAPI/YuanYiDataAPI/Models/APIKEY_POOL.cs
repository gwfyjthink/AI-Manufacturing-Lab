namespace YuanYiDataAPI
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;
    using System.Data.Entity.Spatial;

    public partial class APIKEY_POOL
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int id { get; set; }

        [Key]
        [StringLength(50)]
        public string APIKey { get; set; }

        [Required]
        [StringLength(50)]
        public string customer { get; set; }

        public DateTime Cdt { get; set; }

        [Required]
        public string remark { get; set; }
    }
}
