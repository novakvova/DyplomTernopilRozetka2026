using Microsoft.Extensions.DependencyInjection;
using Rozetka.Application.Account;
using Rozetka.Application.Catalog;
using Rozetka.Application.Weather;

namespace Rozetka.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddScoped<IWeatherForecastService, WeatherForecastService>();
            services.AddScoped<ICategoryService, CategoryService>();
            services.AddScoped<IProductService, ProductService>();
            services.AddScoped<IAccountService, AccountService>();
            return services;
        }
    }
}
