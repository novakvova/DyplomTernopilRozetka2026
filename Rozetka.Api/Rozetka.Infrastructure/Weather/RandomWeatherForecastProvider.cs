using Rozetka.Application.Weather;
using Rozetka.Domain.Entities;

namespace Rozetka.Infrastructure.Weather
{
    /// <summary>Generates random forecasts; placeholder until a real weather source exists.</summary>
    public class RandomWeatherForecastProvider : IWeatherForecastProvider
    {
        private static readonly string[] Summaries =
        [
            "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
        ];

        public Task<IReadOnlyList<WeatherForecast>> GetForecastAsync(DateOnly startDate, int days, CancellationToken cancellationToken)
        {
            IReadOnlyList<WeatherForecast> result = Enumerable.Range(0, days)
                .Select(offset => new WeatherForecast
                {
                    Date = startDate.AddDays(offset),
                    TemperatureC = Random.Shared.Next(-20, 55),
                    Summary = Summaries[Random.Shared.Next(Summaries.Length)]
                })
                .ToArray();

            return Task.FromResult(result);
        }
    }
}
