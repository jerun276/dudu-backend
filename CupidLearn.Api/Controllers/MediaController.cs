using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CupidLearn.Application.Abstractions;

namespace CupidLearn.Api.Controllers
{
    [Route("api/media")]
    [ApiController]
    [Authorize]
    public class MediaController : ControllerBase
    {
        private const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB

        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp", ".gif",
            ".mp3", ".wav", ".m4a", ".ogg",
            ".mp4", ".webm",
            ".pdf"
        };

        private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "image/jpeg", "image/png", "image/webp", "image/gif",
            "audio/mpeg", "audio/wav", "audio/x-wav", "audio/mp4", "audio/ogg",
            "video/mp4", "video/webm",
            "application/pdf"
        };

        private readonly IFileStorageService _storage;

        public MediaController(IFileStorageService storage)
        {
            _storage = storage;
        }

        [HttpPost("upload")]
        [RequestSizeLimit(MaxFileSizeBytes)]
        public async Task<IActionResult> Upload(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded.");

            if (file.Length > MaxFileSizeBytes)
                return BadRequest("File exceeds the 10 MB size limit.");

            var fileName = Path.GetFileName(file.FileName);
            var extension = Path.GetExtension(fileName);
            if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
                return BadRequest("Unsupported file type.");

            if (string.IsNullOrWhiteSpace(file.ContentType) || !AllowedContentTypes.Contains(file.ContentType))
                return BadRequest("Unsupported content type.");

            using var stream = file.OpenReadStream();
            var url = await _storage.UploadAsync(stream, fileName, file.ContentType);

            return Ok(new { Url = url });
        }
    }
}
