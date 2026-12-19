namespace Darna.Services
{
    // Vérifie, enregistre et supprime les fichiers images des logements
    public class ImageService
    {
        private const long MaxSize = 2 * 1024 * 1024; // 2 Mo
        private readonly IWebHostEnvironment _environment;

        public ImageService(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        // Dossier où les images sont rangées
        private string GetFolder()
        {
            return Path.Combine(_environment.WebRootPath, "uploads", "properties");
        }

        // Vérifie une image. Retourne un message d'erreur, ou null si elle est correcte.
        public async Task<string?> Check(IFormFile file)
        {
            if (file.Length == 0)
            {
                return "Le fichier " + file.FileName + " est vide.";
            }

            if (file.Length > MaxSize)
            {
                return "Le fichier " + file.FileName + " dépasse 2 Mo.";
            }

            var extension = Path.GetExtension(file.FileName).ToLower();

            if (extension != ".jpg" && extension != ".jpeg" && extension != ".png")
            {
                return "Le fichier " + file.FileName + " n'est pas une image JPG ou PNG.";
            }

            // On regarde les premiers octets : le vrai type du fichier, pas seulement son nom
            var start = new byte[4];
            using (var stream = file.OpenReadStream())
            {
                await stream.ReadExactlyAsync(start, 0, (int)Math.Min(4, file.Length));
            }

            bool isJpeg = start[0] == 0xFF && start[1] == 0xD8 && start[2] == 0xFF;
            bool isPng = start[0] == 0x89 && start[1] == 0x50 && start[2] == 0x4E && start[3] == 0x47;

            if (extension == ".png" && !isPng)
            {
                return "Le fichier " + file.FileName + " n'est pas un vrai PNG.";
            }

            if (extension != ".png" && !isJpeg)
            {
                return "Le fichier " + file.FileName + " n'est pas un vrai JPG.";
            }

            return null;
        }

        // Enregistre l'image avec un nom unique et retourne son chemin (celui gardé en base)
        public async Task<string> Save(IFormFile file)
        {
            var extension = Path.GetExtension(file.FileName).ToLower();
            var fileName = Guid.NewGuid().ToString("N") + extension;

            Directory.CreateDirectory(GetFolder());

            var fullPath = Path.Combine(GetFolder(), fileName);
            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return "/uploads/properties/" + fileName;
        }

        // Supprime le fichier (Path.GetFileName empêche de sortir du dossier)
        public void Delete(string path)
        {
            var fullPath = Path.Combine(GetFolder(), Path.GetFileName(path));

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
    }
}
