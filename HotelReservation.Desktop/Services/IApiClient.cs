namespace HotelReservation.Desktop.Services;

public interface IApiClient
{
    Task<T> GetAsync<T>(string path, CancellationToken cancellationToken = default);
    Task<TResponse> PostAsync<TRequest, TResponse>(string path, TRequest body, CancellationToken cancellationToken = default);
    Task PostAsync<TRequest>(string path, TRequest body, CancellationToken cancellationToken = default);
    Task PostAsync(string path, CancellationToken cancellationToken = default);
    Task PutAsync<TRequest>(string path, TRequest body, CancellationToken cancellationToken = default);
    Task DeleteAsync(string path, CancellationToken cancellationToken = default);
    Task<byte[]> GetBytesAsync(string path, CancellationToken cancellationToken = default);
}
