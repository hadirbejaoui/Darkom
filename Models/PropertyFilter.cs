namespace Darna.Models
{
    // Les critères de recherche, de filtre et de tri de la liste des logements
    public class PropertyFilter
    {
        public string? Search { get; set; }
        public int? TypeId { get; set; }
        public string? City { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public int? MinSurface { get; set; }
        public int? Bedrooms { get; set; }
        public int? Bathrooms { get; set; }
        public List<int> FeatureIds { get; set; } = new();
        public bool OnlyAvailable { get; set; }

        // price_asc, price_desc, surface_asc, surface_desc, recent
        public string Sort { get; set; } = "recent";
    }
}
