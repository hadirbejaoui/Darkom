using System.ComponentModel.DataAnnotations.Schema;

namespace Darna.Models
{
    // Les 3 statuts possibles d'un logement
    public static class PropertyStatus
    {
        public const string Available = "Disponible";
        public const string Rented = "Louée";
        public const string Unavailable = "Indisponible";
    }

    // Un logement (Name = le titre de l'annonce)
    public class Property
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string? Address { get; set; }

        public string? Description { get; set; }
        public string City { get; set; } = "";

        public int? PropertyTypeId { get; set; }
        public PropertyType? PropertyType { get; set; }

        public decimal MonthlyRent { get; set; }
        public int Surface { get; set; }
        public int Bedrooms { get; set; }
        public int Bathrooms { get; set; }
        public int Capacity { get; set; }
        public int? Floor { get; set; }

        public string Status { get; set; } = PropertyStatus.Available;

        // Propriétaire du logement
        public string? OwnerId { get; set; }
        public ApplicationUser? Owner { get; set; }

        // Dépôt de garantie demandé à la réservation
        public decimal Deposit { get; set; }

        // Modération par l'administrateur : Pending, Approved ou Rejected
        public string ModerationStatus { get; set; } = "Pending";

        public List<Reservation> Reservations { get; set; } = new();

        // Autre nom du titre, utilisé par les avis et les réservations
        [NotMapped]
        public string Title => Name;

        // Suppression logique : le logement reste en base mais n'est plus affiché
        public bool IsDeleted { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public List<PropertyImage> Images { get; set; } = new();
        public List<Feature> Features { get; set; } = new();

        // Chemin de l'image principale (ou de la première image, ou vide)
        [NotMapped]
        public string? MainImagePath
        {
            get
            {
                foreach (var image in Images)
                {
                    if (image.IsMain)
                    {
                        return image.FilePath;
                    }
                }

                if (Images.Count > 0)
                {
                    return Images[0].FilePath;
                }

                return null;
            }
        }
    }
}
