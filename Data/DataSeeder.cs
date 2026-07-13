using Microsoft.AspNetCore.Identity;

namespace SportEquipment.Mvc.Data
{
    public static class DataSeeder
    {
        public static async Task SeedRolesAndUsersAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<IdentityUser>>();

            // 1. Tự động tạo 3 Quyền (Role)
            string[] roleNames = { "Admin", "Staff", "User" };
            foreach (var roleName in roleNames)
            {
                // Tách lệnh kiểm tra ra một biến bool riêng để tránh lỗi biên dịch
                bool roleExists = await roleManager.RoleExistsAsync(roleName);
                if (!roleExists)
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }

            // 2. Tự động tạo tài khoản Admin
            var adminExists = await userManager.FindByEmailAsync("admin@sporthub.test");
            if (adminExists == null)
            {
                var admin = new IdentityUser { UserName = "admin@sporthub.test", Email = "admin@sporthub.test", EmailConfirmed = true };
                var result = await userManager.CreateAsync(admin, "Admin@123");
                if (result.Succeeded) await userManager.AddToRoleAsync(admin, "Admin");
            }

            // 3. Tự động tạo tài khoản Staff
            var staffExists = await userManager.FindByEmailAsync("staff@sporthub.test");
            if (staffExists == null)
            {
                var staff = new IdentityUser { UserName = "staff@sporthub.test", Email = "staff@sporthub.test", EmailConfirmed = true };
                var result = await userManager.CreateAsync(staff, "Staff@123");
                if (result.Succeeded) await userManager.AddToRoleAsync(staff, "Staff");
            }

            // 4. Tự động tạo tài khoản User (Khách hàng)
            var userExists = await userManager.FindByEmailAsync("user@sporthub.test");
            if (userExists == null)
            {
                var user = new IdentityUser { UserName = "user@sporthub.test", Email = "user@sporthub.test", EmailConfirmed = true };
                var result = await userManager.CreateAsync(user, "User@123");
                if (result.Succeeded) await userManager.AddToRoleAsync(user, "User");
            }
        }
    }
}