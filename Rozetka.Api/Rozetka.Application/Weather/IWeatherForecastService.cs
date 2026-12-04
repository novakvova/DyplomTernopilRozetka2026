using Rozetka.Domain.Entities;

namespace Rozetka.Application.Weather
{
    public interface IWeatherForecastService
    {
        Task<IReadOnlyList<WeatherForecast>> GetNextDaysAsync(int days, CancellationToken cancellationToken);
    }
}
