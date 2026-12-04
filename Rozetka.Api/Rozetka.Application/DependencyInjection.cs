using Microsoft.Extensions.DependencyInjection;
using Rozetka.Application.Weather;

namespace Rozetka.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddScoped<IWeatherForecastService, WeatherForecastService>();
            return services;
        }
    }
}
