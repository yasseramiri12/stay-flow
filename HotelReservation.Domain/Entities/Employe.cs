using HotelReservation.Domain.Enum;

namespace HotelReservation.Domain.Entities;

public class Employe
{
    public string Poste { get; set; } = string.Empty;
    public RoleEmploye Role { get; set; }
    public DateTime DateEmbauche { get; set; }
}