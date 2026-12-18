using AuthenticationLab.Data;
using AuthenticationLab.Models;
using Microsoft.AspNetCore.Identity;

namespace AuthenticationLab.Extensions;

public static class IdentityServiceExtensions
{
    public static IServiceCollection AddApplicationIdentity(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddIdentityApiEndpoints<ApplicationUser>(
            options =>
            {
                options.Password.RequiredLength =
                    configuration.GetValue<int>(
                        "IdentitySettings:PasswordRequiredLength", 16);

                options.Lockout.AllowedForNewUsers = true;

                options.Lockout.MaxFailedAccessAttempts =
                    configuration.GetValue<int>(
                        "IdentitySettings:MaxFailedAccessAttempts", 5);

                options.Lockout.DefaultLockoutTimeSpan =
                    TimeSpan.FromMinutes(
                        configuration.GetValue<int>(
                            "IdentitySettings:LockoutMinutes", 15));
            })
            .AddEntityFrameworkStores<ApplicationDbContext>();

        return services;
    }
}