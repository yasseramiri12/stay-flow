namespace HotelReservation.Domain.Entities;

public class Client
{
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;
    public string Telephone { get; set; } = string.Empty;
    public string Pays { get; set; } = string.Empty;
    public int PointsFidelite { get; set; }
}