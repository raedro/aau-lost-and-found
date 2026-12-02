using System.Configuration;
using System.Data.Common;
using System.Data.Entity;
using System.Data.SqlClient;
using LostAndFound.Infrastructure;

namespace LostAndFound.Models
{
    public class LostAndFoundContext : DbContext
    {
        public LostAndFoundContext() : base(CreateConnection(), contextOwnsConnection: true)
        {
            Database.SetInitializer(new DbInitializer());

            Configuration.ValidateOnSaveEnabled = false;
        }

        /// <summary>
        /// Connection string, first match wins:
        ///   1. DB_CONNECTION_STRING  (full SQL Server connection string)
        ///   2. RDS_HOSTNAME / RDS_PORT / RDS_DB_NAME / RDS_USERNAME / RDS_PASSWORD
        ///      (what Elastic Beanstalk sets when an RDS instance is attached)
        ///   3. Web.config "LostAndFoundConnection" (LocalDB, for running in Visual Studio)
        /// </summary>
        private static DbConnection CreateConnection()
        {
            var full = AppSettings.Get("DB_CONNECTION_STRING");
            if (full != null) return new SqlConnection(full);

            var host = AppSettings.Get("RDS_HOSTNAME");
            if (host != null)
            {
                var builder = new SqlConnectionStringBuilder
                {
                    DataSource               = host + "," + (AppSettings.Get("RDS_PORT") ?? "1433"),
                    InitialCatalog           = AppSettings.Get("RDS_DB_NAME") ?? "LostAndFound",
                    UserID                   = AppSettings.Get("RDS_USERNAME"),
                    Password                 = AppSettings.Get("RDS_PASSWORD"),
                    MultipleActiveResultSets = true,
                    Encrypt                  = true,
                    // RDS uses an Amazon CA that is not in the Windows trust store by default.
                    // Traffic is still encrypted; install the RDS CA bundle to turn this off.
                    TrustServerCertificate   = true
                };
                return new SqlConnection(builder.ConnectionString);
            }

            var local = ConfigurationManager.ConnectionStrings["LostAndFoundConnection"].ConnectionString;
            return new SqlConnection(local);
        }

        public DbSet<User>     Users      { get; set; }
        public DbSet<Item>     Items      { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Location> Locations  { get; set; }
        public DbSet<Message>  Messages   { get; set; }
        public DbSet<Claim>    Claims     { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>()    .ToTable("Users");
            modelBuilder.Entity<Item>()    .ToTable("Items");
            modelBuilder.Entity<Category>().ToTable("Categories");
            modelBuilder.Entity<Location>().ToTable("Locations");
            modelBuilder.Entity<Message>() .ToTable("Messages");
            modelBuilder.Entity<Claim>()   .ToTable("Claims");
            base.OnModelCreating(modelBuilder);
        }
    }
}
