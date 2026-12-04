using Microsoft.Extensions.DependencyInjection;
using Rozetka.Application.Weather;
using Rozetka.Infrastructure.Weather;

namespace Rozetka.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services)
        {
            services.AddSingleton<IWeatherForecastProvider, RandomWeatherForecastProvider>();
            return services;
        }
    }
}
