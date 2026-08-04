namespace YuanYiDataAPI
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;
    using System.Data.Entity.Spatial;

    public partial class APIKEY_POOL_LOCATION
    {
        public int id { get; set; }

        public int APIKeyPoolID { get; set; }

        public int locationID { get; set; }

        public DateTime Cdt { get; set; }
    }
}
