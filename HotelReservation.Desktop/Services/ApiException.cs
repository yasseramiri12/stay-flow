using System.Net;

namespace HotelReservation.Desktop.Services;

public sealed class ApiException(HttpStatusCode statusCode, string message, string? detail = null)
    : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
    public string? Detail { get; } = detail;
    public bool IsUnauthorized => StatusCode == HttpStatusCode.Unauthorized;
    public bool IsForbidden => StatusCode == HttpStatusCode.Forbidden;
}
