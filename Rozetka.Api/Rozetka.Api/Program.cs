using System.Text.Json.Serialization;
using Rozetka.Api;
using Rozetka.Api.Middleware;
using Rozetka.Application;
using Rozetka.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddApiSwagger();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
// After AddInfrastructure: AddIdentity sets the cookie scheme, JWT must override it.
builder.Services.AddApiAuthentication(builder.Configuration);
builder.Services.AddApiCors(builder.Configuration);

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseMiddleware<ExceptionHandlingMiddleware>();

var swaggerEnabled = app.Environment.IsDevelopment() ||
                     app.Configuration.GetValue<bool>("Swagger:Enabled");

if (swaggerEnabled)
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Rozetka API v1");
        options.RoutePrefix = "swagger";
        options.DocumentTitle = "Rozetka API — Swagger UI";
    });

    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}

app.UseCors(Rozetka.Api.DependencyInjection.ClientCorsPolicy);

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program;
