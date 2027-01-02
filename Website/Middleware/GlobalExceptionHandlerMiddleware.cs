using System.Net;
using System.Text.Json;

namespace RoyaClinic.Website.Middleware
{
    public class GlobalExceptionHandlerMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionHandlerMiddleware> _logger;
        private readonly IWebHostEnvironment _environment;

        public GlobalExceptionHandlerMiddleware(
            RequestDelegate next,
            ILogger<GlobalExceptionHandlerMiddleware> logger,
            IWebHostEnvironment environment)
        {
            _next = next;
            _logger = logger;
            _environment = environment;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Unhandled exception occurred. Path: {Path}, Method: {Method}, Query: {QueryString}",
                    context.Request.Path,
                    context.Request.Method,
                    context.Request.QueryString);

                await HandleExceptionAsync(context, ex);
            }
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            var response = context.Response;

            // For API routes, return JSON response
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                response.ContentType = "application/json";
                
                var errorResponse = new ErrorResponseModel
                {
                    success = false,
                    message = "An error occurred while processing your request.",
                    error = _environment.IsDevelopment() ? exception.Message : null,
                    stackTrace = _environment.IsDevelopment() ? exception.StackTrace : null,
                    innerException = _environment.IsDevelopment() && exception.InnerException != null
                        ? exception.InnerException
                        : null,
                    requestId = context.TraceIdentifier
                };

                switch (exception)
                {
                    case UnauthorizedAccessException:
                        response.StatusCode = (int)HttpStatusCode.Unauthorized;
                        errorResponse.message = "Unauthorized access.";
                        break;
                    case ArgumentNullException:
                    case ArgumentException:
                        response.StatusCode = (int)HttpStatusCode.BadRequest;
                        errorResponse.message = "Invalid request parameters.";
                        break;
                    case KeyNotFoundException:
                        response.StatusCode = (int)HttpStatusCode.NotFound;
                        errorResponse.message = "Resource not found.";
                        break;
                    default:
                        response.StatusCode = (int)HttpStatusCode.InternalServerError;
                        break;
                }

                var jsonResponse = JsonSerializer.Serialize(errorResponse, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });
                await response.WriteAsync(jsonResponse);
            }
            else
            {
                // For MVC routes, store exception details and redirect to error page
                // Store exception in Items so it can be retrieved in the Error action
                context.Items["Exception"] = exception;
                context.Items["RequestId"] = context.TraceIdentifier;
                context.Items["IsDevelopment"] = _environment.IsDevelopment();
                
                // Clear response before redirect
                if (!response.HasStarted)
                {
                    response.Clear();
                }
                
                // Redirect to error page
                context.Response.Redirect("/Home/Error", permanent: false);
            }
        }
    }

    internal class ErrorResponseModel
    {
        public bool success { get; set; }
        public string message { get; set; }
        public string error { get; set; }
        public string stackTrace { get; set; }
        public Exception innerException { get; set; }
        public string requestId { get; set; }
    }

    public static class GlobalExceptionHandlerMiddlewareExtensions
    {
        public static IApplicationBuilder UseGlobalExceptionHandler(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<GlobalExceptionHandlerMiddleware>();
        }
    }
}

