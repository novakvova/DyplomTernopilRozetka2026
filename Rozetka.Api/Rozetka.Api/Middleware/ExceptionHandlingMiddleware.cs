using Microsoft.AspNetCore.Mvc;
using Rozetka.Application.Common;
using Rozetka.Domain.Exceptions;

namespace Rozetka.Api.Middleware
{
    public sealed class ExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;

        public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (DomainValidationException ex)
            {
                await WriteProblemDetailsAsync(context, StatusCodes.Status400BadRequest, "Validation Error", ex.Message);
            }
            catch (EntityNotFoundException ex)
            {
                await WriteProblemDetailsAsync(context, StatusCodes.Status404NotFound, "Not Found", ex.Message);
            }
            catch (DuplicateEntityException ex)
            {
                await WriteProblemDetailsAsync(context, StatusCodes.Status409Conflict, "Conflict", ex.Message);
            }
            catch (AuthenticationFailedException ex)
            {
                await WriteProblemDetailsAsync(context, StatusCodes.Status401Unauthorized, "Unauthorized", ex.Message);
            }
            catch (AccountBlockedException ex)
            {
                await WriteProblemDetailsAsync(context, StatusCodes.Status403Forbidden, "Forbidden", ex.Message);
            }
            catch (ExternalServiceException ex)
            {
                _logger.LogError(ex, "External service failure while processing {Method} {Path}", context.Request.Method, context.Request.Path);
                await WriteProblemDetailsAsync(context, StatusCodes.Status503ServiceUnavailable, "Service Unavailable", ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception while processing {Method} {Path}", context.Request.Method, context.Request.Path);
                await WriteProblemDetailsAsync(
                    context,
                    StatusCodes.Status500InternalServerError,
                    "Internal Server Error",
                    "An unexpected error occurred while processing the request.");
            }
        }

        private static Task WriteProblemDetailsAsync(HttpContext context, int statusCode, string title, string detail)
        {
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/problem+json";

            var problem = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = context.Request.Path
            };

            return context.Response.WriteAsJsonAsync(problem);
        }
    }
}
