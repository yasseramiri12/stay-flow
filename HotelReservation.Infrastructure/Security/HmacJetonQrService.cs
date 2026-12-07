using System.Security.Cryptography;
using System.Text;
using HotelReservation.Application.Abstractions;

namespace HotelReservation.Infrastructure.Security;

public sealed class HmacJetonQrService : IJetonQrService
{
    private readonly byte[] _secretKey;

    public HmacJetonQrService(string secretKey)
    {
        if (string.IsNullOrWhiteSpace(secretKey) || secretKey.Length < 16)
            throw new ArgumentException("La clé secrète HMAC doit contenir au moins 16 caractères.", nameof(secretKey));

        _secretKey = Encoding.UTF8.GetBytes(secretKey);
    }

    public string Generer(Guid reservationId, string reference)
    {
        if (string.IsNullOrWhiteSpace(reference))
            throw new ArgumentException("La référence est obligatoire.", nameof(reference));

        var payload = $"{reservationId:N}|{reference}";
        var sig = CalculerSignature(payload);
        return $"{payload}|{sig}";
    }

    public bool Valider(string jeton, out Guid reservationId, out string reference)
    {
        reservationId = Guid.Empty;
        reference = string.Empty;

        if (string.IsNullOrWhiteSpace(jeton))
            return false;

        var parts = jeton.Split('|');
        if (parts.Length != 3)
            return false;

        if (!Guid.TryParseExact(parts[0], "N", out reservationId))
            return false;

        reference = parts[1];
        if (string.IsNullOrWhiteSpace(reference))
            return false;

        var expectedSig = CalculerSignature($"{parts[0]}|{reference}");
        var actualBytes = Encoding.ASCII.GetBytes(parts[2]);
        var expectedBytes = Encoding.ASCII.GetBytes(expectedSig);

        return actualBytes.Length == expectedBytes.Length
            && CryptographicOperations.FixedTimeEquals(actualBytes, expectedBytes);
    }

    private string CalculerSignature(string payload)
    {
        var payloadBytes = Encoding.UTF8.GetBytes(payload);
        var hash = HMACSHA256.HashData(_secretKey, payloadBytes);
        return Convert.ToBase64String(hash)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }
}
