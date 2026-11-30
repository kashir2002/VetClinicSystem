using Microsoft.AspNetCore.Identity;
using VetClinic.Models;
using Microsoft.EntityFrameworkCore;

namespace VetClinic.Data
{
    public static class DbSeeder
    {
        public static async Task SeedRolesAndAdminAsync(IServiceProvider services)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();


            // 1. Create the three roles if they don't exist yet
            string[] roles = { "Admin", "Veterinarian", "Member" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // 2. Create the admin user if it doesn't exist yet
            const string adminEmail = "b211200559@sakarya.edu.tr";
            var admin = await userManager.FindByEmailAsync(adminEmail);

            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true,
                    FullName = "Admin"
                };

                var result = await userManager.CreateAsync(admin, "sau");
                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    throw new Exception("Admin user could not be created: " + errors);
                }
            }

            // 3. Make sure the admin has the Admin role
            if (!await userManager.IsInRoleAsync(admin, "Admin"))
            {
                await userManager.AddToRoleAsync(admin, "Admin");
            }
            // 3. Default clinic hours: Mon–Fri 09:00–18:00, Sat 10:00–14:00, Sun closed
            var context = services.GetRequiredService<ApplicationDbContext>();

            if (!await context.ClinicHours.AnyAsync())
            {
                foreach (var day in Enum.GetValues<DayOfWeek>())
                {
                    var hour = day switch
                    {
                        DayOfWeek.Sunday => new ClinicHour { DayOfWeek = day, IsOpen = false },
                        DayOfWeek.Saturday => new ClinicHour { DayOfWeek = day, IsOpen = true, OpenTime = new TimeOnly(10, 0), CloseTime = new TimeOnly(14, 0) },
                        _ => new ClinicHour { DayOfWeek = day, IsOpen = true, OpenTime = new TimeOnly(9, 0), CloseTime = new TimeOnly(18, 0) }
                    };
                    context.ClinicHours.Add(hour);
                }
                await context.SaveChangesAsync();
            }
        }

    }


}
