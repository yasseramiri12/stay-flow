namespace HotelReservation.Domain.Entities;

public abstract class Utilisateur
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public string Email { get; protected set; } = string.Empty;
    public string MotDePasseHash { get; protected set; } = string.Empty;
    public bool EstActif { get; protected set; } = true;

    public void Activer() => EstActif = true;
    public void Desactiver() => EstActif = false;

    public void ChangerMotDePasseHash(string nouveauHash)
    {
        if (string.IsNullOrWhiteSpace(nouveauHash))
            throw new ArgumentException("Le hash du mot de passe est obligatoire.");

        MotDePasseHash = nouveauHash;
    }
}