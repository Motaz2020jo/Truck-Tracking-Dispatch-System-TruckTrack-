using TruckTrack.Core.Exceptions;
using TruckTrack.Core.Storage;

namespace TruckTrack.Infra.Storage
{
    public class LocalImageService : IImageService
    {
        private readonly string _folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Images", "Trucks");
        private readonly string _podFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Images", "Pods");
        private static readonly string[] Allowed = [".jpg", ".jpeg", ".png", ".webp"];

        // Validate and save a truck image locally, returning its relative public URL
        public async Task<string> SaveTruckImageAsync(Stream content, string fileName, long length)
        {
            if (length == 0 || length > 2 * 1024 * 1024)
            {
                throw new BadRequestException("Image must be less than 2 MB");
            }

            var ext = Path.GetExtension(fileName).ToLowerInvariant();
            if (!Allowed.Contains(ext))
            {
                throw new BadRequestException("Only .jpg, .jpeg, .png, .webp");
            }

            Directory.CreateDirectory(_folder);

            // Use a GUID filename to prevent collisions and path traversal issues
            var name = $"{Guid.NewGuid()}{ext}";
            var fullPath = Path.Combine(_folder, name);

            await using var file = File.Create(fullPath);
            await content.CopyToAsync(file);

            return "/Images/Trucks/" + name;
        }

        // Delete a truck image by file name from the trucks directory
        public void DeleteTruckImage(string imageUrl)
        {
            DeleteFromFolder(_folder, imageUrl);
        }

        // Validate size, extension, and file signature before saving a proof-of-delivery photo
        public async Task<string> SavePodImageAsync(Stream content,string fileName, long length,CancellationToken cancellationToken = default)
        {
            if (length == 0 || length > 5 * 1024 * 1024)
            {
                throw new BadRequestException("Proof of delivery photo must be less than 5 MB.");
            }

            var ext = Path.GetExtension(fileName).ToLowerInvariant();
            if (!Allowed.Contains(ext))
            {
                throw new BadRequestException("Only .jpg, .jpeg, .png, and .webp images are allowed.");
            }

            // Verify magic bytes so renamed non-image files are rejected
            if (!await HasValidImageHeaderAsync(content, ext, cancellationToken))
            {
                throw new BadRequestException("The uploaded file is not a valid image.");
            }

            Directory.CreateDirectory(_podFolder);

            var name = $"{Guid.NewGuid()}{ext}";
            var fullPath = Path.Combine(_podFolder, name);

            await using var file = File.Create(fullPath);
            await content.CopyToAsync(file, cancellationToken);

            return "/Images/Pods/" + name;
        }

        // Delete a proof-of-delivery image by file name from the POD directory
        public void DeletePodImage(string imageUrl)
        {
            DeleteFromFolder(_podFolder, imageUrl);
        }

        // Safely resolve and delete a file inside a target folder if it exists
        private static void DeleteFromFolder(string folder, string imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl))
            {
                return;
            }

            // Extract only the file name to strip any directory segments
            var safeFileName = Path.GetFileName(imageUrl);
            if (string.IsNullOrWhiteSpace(safeFileName))
            {
                return;
            }

            var path = Path.Combine(folder, safeFileName);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        // Check file header magic bytes against the expected image format and reset stream position
        private static async Task<bool> HasValidImageHeaderAsync( Stream stream, string extension,  CancellationToken cancellationToken)
        {
            var header = new byte[12];
            var bytesRead = await stream.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);

            // Rewind stream so subsequent copy operations read from the beginning
            if (stream.CanSeek)
            {
                stream.Position = 0;
            }

            if (bytesRead < 4)
            {
                return false;
            }

            return extension switch
            {
                ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
                ".png" => bytesRead >= 8 &&
                          header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                          header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
                ".webp" => bytesRead >= 12 &&
                           header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                           header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
                _ => false
            };
        }
    }
}