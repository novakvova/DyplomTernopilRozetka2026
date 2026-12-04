using Microsoft.AspNetCore.Mvc;
using Rozetka.Api.Contracts;
using Rozetka.Application.Weather;

namespace Rozetka.Api.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class WeatherForecastController : ControllerBase
    {
        private readonly IWeatherForecastService _weatherService;

        public WeatherForecastController(IWeatherForecastService weatherService)
        {
            _weatherService = weatherService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<WeatherForecastResponse>>> Get(CancellationToken cancellationToken)
        {
            var forecasts = await _weatherService.GetNextDaysAsync(5, cancellationToken);
            return Ok(forecasts.Select(WeatherForecastResponse.From).ToArray());
        }
    }
}
