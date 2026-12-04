using Rozetka.Domain.Entities;

namespace Rozetka.Application.Weather
{
    public class WeatherForecastService : IWeatherForecastService
    {
        private readonly IWeatherForecastProvider _provider;

        public WeatherForecastService(IWeatherForecastProvider provider)
        {
            _provider = provider;
        }

        public Task<IReadOnlyList<WeatherForecast>> GetNextDaysAsync(int days, CancellationToken cancellationToken)
        {
            // Forecast starts tomorrow, as in the original template.
            var startDate = DateOnly.FromDateTime(DateTime.Now.AddDays(1));
            return _provider.GetForecastAsync(startDate, days, cancellationToken);
        }
    }
}
