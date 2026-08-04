namespace YuanYiDataAPI
{
    using System;
    using System.Data.Entity;
    using System.ComponentModel.DataAnnotations.Schema;
    using System.Linq;

    public partial class YuanYiDataDB : DbContext
    {
        public YuanYiDataDB()
            : base("name=YuanYiDataDB")
        {
        }

        public virtual DbSet<APIKEY_POOL> APIKEY_POOL { get; set; }
        public virtual DbSet<APIKEY_POOL_LOCATION> APIKEY_POOL_LOCATION { get; set; }
        public virtual DbSet<CALLWEBAPI_LOG> CALLWEBAPI_LOG { get; set; }
        public virtual DbSet<SHILIAN_DEVICE> SHILIAN_DEVICE { get; set; }
        public virtual DbSet<SHILIAN_LOCATION> SHILIAN_LOCATION { get; set; }
        public virtual DbSet<SHILIAN_DEVICE_LOG> SHILIAN_DEVICE_LOG { get; set; }
        public virtual DbSet<TEMP_SHILIAN_DEVICE> TEMP_SHILIAN_DEVICE { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            modelBuilder.Entity<APIKEY_POOL>()
                .Property(e => e.APIKey)
                .IsUnicode(false);

            modelBuilder.Entity<CALLWEBAPI_LOG>()
                .Property(e => e.Type)
                .IsUnicode(false);
        }
    }
}
