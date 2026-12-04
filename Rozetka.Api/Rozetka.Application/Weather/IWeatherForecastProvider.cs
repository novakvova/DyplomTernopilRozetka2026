using Rozetka.Domain.Entities;

namespace Rozetka.Application.Weather
{
    /// <summary>Source of forecast data. Implemented in Infrastructure.</summary>
    public interface IWeatherForecastProvider
    {
        Task<IReadOnlyList<WeatherForecast>> GetForecastAsync(DateOnly startDate, int days, CancellationToken cancellationToken);
    }
}
