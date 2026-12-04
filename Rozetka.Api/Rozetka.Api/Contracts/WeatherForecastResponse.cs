using Rozetka.Domain.Entities;

namespace Rozetka.Api.Contracts
{
    public record WeatherForecastResponse(DateOnly Date, int TemperatureC, int TemperatureF, string? Summary)
    {
        public static WeatherForecastResponse From(WeatherForecast forecast) =>
            new(forecast.Date, forecast.TemperatureC, forecast.TemperatureF, forecast.Summary);
    }
}
