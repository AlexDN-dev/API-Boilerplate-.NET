using BLL.Interfaces;
using BLL.Services;
using DAL.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace BLL.Extensions;

public static class BllServiceCollectionExtensions
{
    public static IServiceCollection AddBll(this IServiceCollection services, string connectionString)
    {
        services.AddDal(connectionString);
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IEmailService, EmailService>();
        return services;
    }
}
