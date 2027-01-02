using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Filters
{
    /// <summary>Another clinic's record is answered as if it did not exist.</summary>
    public class ClinicBoundaryFilter : IExceptionFilter
    {
        private readonly ILogger<ClinicBoundaryFilter> _logger;

        public ClinicBoundaryFilter(ILogger<ClinicBoundaryFilter> logger) => _logger = logger;

        public void OnException(ExceptionContext context)
        {
            if (context.Exception is ClinicBoundaryException)
            {
                _logger.LogWarning(context.Exception, "Refused a change outside the current clinic");
                context.Result = new NotFoundResult();
                context.ExceptionHandled = true;
            }
        }
    }
}
