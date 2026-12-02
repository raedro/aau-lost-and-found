using System.Collections.Generic;
using System.Data.Entity;
using LostAndFound.Infrastructure;

namespace LostAndFound.Models
{

    public class DbInitializer : CreateDatabaseIfNotExists<LostAndFoundContext>
    {
        protected override void Seed(LostAndFoundContext context)
        {
            var categories = new List<Category>
            {
                new Category { CategoryName = "Electronics" },
                new Category { CategoryName = "Books & Stationery" },
                new Category { CategoryName = "Clothing & Accessories" },
                new Category { CategoryName = "Keys" },
                new Category { CategoryName = "Bags & Backpacks" },
                new Category { CategoryName = "ID Cards & Documents" },
                new Category { CategoryName = "Glasses & Sunglasses" },
                new Category { CategoryName = "Other" }
            };
            categories.ForEach(c => context.Categories.Add(c));

            var locations = new List<Location>
            {
                new Location { LocationName = "Faculty of Information Technology" },
                new Location { LocationName = "Faculty of Allied Medical Sciences" },
                new Location { LocationName = "Faculty of Physical Education" },
                new Location { LocationName = "Faculty of Business" },
                new Location { LocationName = "Faculty of Cosmetology" },
                new Location { LocationName = "Faculty of Medicine" },
                new Location { LocationName = "Faculty of Nursing" },
                new Location { LocationName = "Faculty of Arts and Fine Arts" },
                new Location { LocationName = "Faculty of Engineering" },
                new Location { LocationName = "Arena" },
                new Location { LocationName = "BLK" },
                new Location { LocationName = "Top" },
                new Location { LocationName = "Espresso Lab" },
                new Location { LocationName = "Cart" }
            };
            locations.ForEach(l => context.Locations.Add(l));

            // The admin account is only created when ADMIN_INITIAL_PASSWORD is set
            // (environment variable or appSettings). There is no default password.
            var adminPassword = AppSettings.Get("ADMIN_INITIAL_PASSWORD");
            if (adminPassword != null)
            {
                context.Users.Add(new User
                {
                    FullName     = "System Admin",
                    StudentId    = AppSettings.Get("ADMIN_STUDENT_ID") ?? "admin",
                    Email        = AppSettings.Get("ADMIN_EMAIL") ?? "admin@aau.edu.jo",
                    UserName     = "admin",
                    PasswordHash = PasswordHasher.Hash(adminPassword),
                    Role         = "Admin"
                });
            }

            context.SaveChanges();
            base.Seed(context);
        }
    }
}
