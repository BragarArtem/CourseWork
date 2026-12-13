using Microsoft.EntityFrameworkCore;

using var db = new CrustContext();
db.Database.Migrate();
Console.WriteLine("base is up to date");