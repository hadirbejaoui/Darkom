namespace Darna.Models
{
    // Une image d'un logement (le fichier est dans wwwroot, la base garde seulement son chemin)
    public class PropertyImage
    {
        public int Id { get; set; }

        public int PropertyId { get; set; }
        public Property Property { get; set; } = null!;

        public string FilePath { get; set; } = "";
        public bool IsMain { get; set; }
    }
}
