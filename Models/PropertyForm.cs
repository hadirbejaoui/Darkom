using System.ComponentModel.DataAnnotations;

namespace Darna.Models
{
    // Ce que l'utilisateur remplit dans le formulaire d'ajout / modification
    public class PropertyForm
    {
        [Required(ErrorMessage = "Le titre est obligatoire.")]
        [MaxLength(120, ErrorMessage = "Le titre est limité à 120 caractères.")]
        [Display(Name = "Titre")]
        public string Name { get; set; } = "";

        [MaxLength(2000, ErrorMessage = "La description est limitée à 2000 caractères.")]
        [Display(Name = "Description")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "L'adresse est obligatoire.")]
        [MaxLength(200)]
        [Display(Name = "Adresse")]
        public string? Address { get; set; }

        [Required(ErrorMessage = "La ville est obligatoire.")]
        [MaxLength(80)]
        [Display(Name = "Ville")]
        public string City { get; set; } = "";

        [Required(ErrorMessage = "Choisissez un type de bien.")]
        [Display(Name = "Type de bien")]
        public int? PropertyTypeId { get; set; }

        [Required(ErrorMessage = "Le loyer est obligatoire.")]
        [Range(0.001, 1000000, ErrorMessage = "Le loyer doit être supérieur à 0.")]
        [Display(Name = "Loyer mensuel (DT)")]
        public decimal? MonthlyRent { get; set; }

        [Range(0, 1000000, ErrorMessage = "Le dépôt de garantie ne peut pas être négatif.")]
        [Display(Name = "Dépôt de garantie (DT)")]
        public decimal Deposit { get; set; }

        [Required(ErrorMessage = "La surface est obligatoire.")]
        [Range(1, 100000, ErrorMessage = "La surface doit être supérieure à 0.")]
        [Display(Name = "Surface (m²)")]
        public int? Surface { get; set; }

        [Required(ErrorMessage = "Le nombre de chambres est obligatoire.")]
        [Range(0, 50, ErrorMessage = "Nombre de chambres incorrect.")]
        [Display(Name = "Chambres")]
        public int? Bedrooms { get; set; }

        [Required(ErrorMessage = "Le nombre de salles de bain est obligatoire.")]
        [Range(0, 50, ErrorMessage = "Nombre de salles de bain incorrect.")]
        [Display(Name = "Salles de bain")]
        public int? Bathrooms { get; set; }

        [Required(ErrorMessage = "La capacité est obligatoire.")]
        [Range(1, 100, ErrorMessage = "La capacité doit être d'au moins 1 personne.")]
        [Display(Name = "Personnes accueillies")]
        public int? Capacity { get; set; }

        [Range(-5, 200, ErrorMessage = "Étage incorrect.")]
        [Display(Name = "Étage")]
        public int? Floor { get; set; }

        [Required(ErrorMessage = "Choisissez un statut.")]
        [Display(Name = "Statut")]
        public string Status { get; set; } = PropertyStatus.Available;

        // Propriétaire (choisi seulement par l'administrateur)
        [Display(Name = "Propriétaire")]
        public string? OwnerId { get; set; }

        // Caractéristiques cochées
        public List<int>? FeatureIds { get; set; }

        // Nouvelles images envoyées
        public List<IFormFile>? NewImages { get; set; }
    }
}
