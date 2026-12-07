namespace HotelReservation.Domain.Entities;

public class ImageChambre
{
    public Guid Id { get; private set; }
    public string Url { get; private set; } = string.Empty;
    public int Ordre { get; private set; }

    public Guid TypeChambreId { get; private set; }
    public TypeChambre TypeChambre { get; private set; } = null!;
    
    private ImageChambre() { }
    
    public ImageChambre(string url, int ordre, Guid typeChambreId)
    {
        if (string.IsNullOrWhiteSpace(url))
            throw new ArgumentException("L'URL de l'image est obligatoire.");
        if (ordre < 0)
            throw new ArgumentException("L'ordre de l'image ne peut pas être négatif.");

        Id = Guid.NewGuid();
        Url = url;
        Ordre = ordre;
        TypeChambreId = typeChambreId;
    }

    internal static ImageChambre Reconstituer(Guid id, string url, int ordre, Guid typeChambreId)
    {
        return new ImageChambre
        {
            Id = id,
            Url = url,
            Ordre = ordre,
            TypeChambreId = typeChambreId
        };
    }
}
    