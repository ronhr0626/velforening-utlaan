using Utlaan.Core.Models;

namespace Utlaan.Web.Data;

// Inserts the starting items once, if the table is empty
public static class DbSeeder
{
    public static void SeedItems(ApplicationDbContext db)
    {
        if (db.Items.Any()) return;

        db.Items.AddRange(
            new Item { Name = "Gressklipper", Description = "Bensindrevet gressklipper" },
            new Item { Name = "Datamaskin", Description = "Bærbar PC" },
            new Item { Name = "Kajakk", Description = "Enmannskajakk med åre og vest" },
            new Item { Name = "Bordtennisbord", Description = "Bordtennisbord med racketer og baller" },
            new Item { Name = "Fotballer med minimål", Description = "4 fotballer og 2 minimål" },
            new Item { Name = "Biljardbord", Description = "Biljardbord med køer og kuler" }
        );
        db.SaveChanges();
    }
}