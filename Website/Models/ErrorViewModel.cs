namespace RoyaClinic.Website.Models;

public class ErrorViewModel
{
    public string? RequestId { get; set; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

    public Exception? Exception { get; set; }

    public string? ExceptionMessage => Exception?.Message;

    public string? StackTrace => Exception?.StackTrace;

    public Exception? InnerException => Exception?.InnerException;

    public bool ShowExceptionDetails { get; set; }
}
