using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Data;

public static class DbInitializer
{
    public static class Roller
    {
        public const string Admin = "Admin";
        public const string Veteriner = "Veteriner";
        public const string Uye = "Uye";
    }

    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await context.Database.MigrateAsync();

        string[] roller = [Roller.Admin, Roller.Veteriner, Roller.Uye];
        foreach (var rol in roller)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        const string adminEmail = "b241200035@sakarya.edu.tr";
        const string adminSifre = "sau";

        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser is null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                AdSoyad = "Efekan Ocak",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(adminUser, adminSifre);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, Roller.Admin);
            }
        }
        else if (!await userManager.IsInRoleAsync(adminUser, Roller.Admin))
        {
            await userManager.AddToRoleAsync(adminUser, Roller.Admin);
        }

        if (!await context.Klinikler.AnyAsync())
        {
            context.Klinikler.Add(new Klinik
            {
                Ad = "Sakarya Pati Veteriner Kliniği",
                Adres = "Serdivan, Sakarya",
                Telefon = "0264 000 00 00",
                AcilisSaati = new TimeSpan(9, 0, 0),
                KapanisSaati = new TimeSpan(18, 0, 0)
            });
            await context.SaveChangesAsync();
        }
    }
}
