using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Rozetka.Infrastructure.Authentication;

namespace Rozetka.Api
{
    public static class DependencyInjection
    {
        public const string ClientCorsPolicy = "ReactClient";

        /// <summary>
        /// JWT Bearer becomes the default scheme (AddIdentity sets the cookie, so this must run after AddInfrastructure).
        /// </summary>
        public static IServiceCollection AddApiAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
            if (Encoding.UTF8.GetByteCount(jwt.Key) < JwtOptions.MinKeyBytes)
            {
                throw new InvalidOperationException(
                    $"'{JwtOptions.SectionName}:Key' is missing or shorter than {JwtOptions.MinKeyBytes} bytes. " +
                    $"Set it with: dotnet user-secrets set \"{JwtOptions.SectionName}:Key\" \"<random 64 chars>\" --project Rozetka.Api/Rozetka.Api.csproj");
            }

            services
                .AddAuthentication(options =>
                {
                    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
                    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                    options.DefaultForbidScheme = JwtBearerDefaults.AuthenticationScheme;
                })
                .AddJwtBearer(options =>
                {
                    // Keep the claim names from the token (id, email, roles) instead of mapping them to long URIs.
                    options.MapInboundClaims = false;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwt.Issuer,
                        ValidateAudience = true,
                        ValidAudience = jwt.Audience,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                        NameClaimType = JwtClaimNames.Email,
                        RoleClaimType = JwtClaimNames.Roles,
                        ClockSkew = TimeSpan.FromMinutes(1)
                    };
                });

            return services;
        }

        /// <summary>CORS for the React client; origins come from "Cors:AllowedOrigins".</summary>
        public static IServiceCollection AddApiCors(this IServiceCollection services, IConfiguration configuration)
        {
            var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();

            services.AddCors(options =>
            {
                options.AddPolicy(ClientCorsPolicy, policy => policy
                    .WithOrigins(origins)
                    .AllowAnyHeader()
                    .AllowAnyMethod());
            });

            return services;
        }

        /// <summary>Swagger with XML comments and an Authorize button for the JWT.</summary>
        public static IServiceCollection AddApiSwagger(this IServiceCollection services)
        {
            services.AddEndpointsApiExplorer();
            services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "Rozetka API",
                    Version = "v1",
                    Description = "Backend REST API for the Rozetka e-commerce application (Catalog, Account, and Admin operations)."
                });

                options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Name = "Authorization",
                    Description = "Paste the token from /api/account/login (without the word Bearer)."
                });

                options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(JwtBearerDefaults.AuthenticationScheme, document)] = new List<string>()
                });

                var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
                if (File.Exists(xmlPath))
                {
                    options.IncludeXmlComments(xmlPath);
                }
            });

            return services;
        }
    }
}
