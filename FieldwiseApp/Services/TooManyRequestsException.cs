namespace FieldwiseApp.Services;

/// <summary>
/// Thrown when the Open-Meteo API answers 429 Too Many Requests: we have asked for too much data too quickly
/// and have to wait before trying again. Its own exception type, so the controller can give the user that exact reason
/// instead of a general "could not fetch".
/// </summary>
/// <param name="message">What went wrong, in words.</param>
/// <param name="innerException">The original HttpRequestException, kept for debugging.</param>
public class TooManyRequestsException(string message, Exception innerException) : Exception(message, innerException)
{
}
