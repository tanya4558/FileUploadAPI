using FileUploadAPI.Data;
using FileUploadAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace FileUploadAPI.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class FileUploadController : ControllerBase
    {
        private readonly FileUploadDbContext _db;
        private readonly ILogger<FileUploadController> _logger;


        public FileUploadController(FileUploadDbContext db, ILogger<FileUploadController> logger)
        {
            _db = db;
            _logger = logger;
        }

        [HttpPost("init")]
        public IActionResult InitUpload([FromBody] int fileCount)
        {
            try
            {
                if (fileCount <= 0)
                {
                    _logger.LogWarning("InitUpload called with invalid fileCount: {FileCount}", fileCount);
                    return BadRequest("File count must be greater than zero.");
                }
                var sessionId = Guid.NewGuid().ToString();
                var session = new UploadSession
                {
                    SessionId = sessionId,
                    FileCount = fileCount,
                    CreatedAt = DateTime.UtcNow
                };
                _db.UploadSessions.Add(session);
                _db.SaveChanges();
                _logger.LogInformation("Upload session initialized: {SessionId} for {FileCount} files", sessionId, fileCount);
                return Ok(new { sessionId });
            }
            catch (DbUpdateException dbEx)
            {
                _logger.LogError(dbEx, "Database error during InitUpload");
                return StatusCode(500, $"Database error: {dbEx.Message}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during InitUpload");
                return StatusCode(500, $"Unexpected error: {ex.Message}");
            }
        }

        private bool HasEnoughDiskSpace(long requiredBytes, string path)
        {
            var absolutePath = Path.GetFullPath(path);
            var root = Path.GetPathRoot(absolutePath);
            var drive = new DriveInfo(root);
            return drive.AvailableFreeSpace > requiredBytes;
        }

        [HttpPost("upload")]
        public async Task<IActionResult> UploadFile([FromForm] FileUploadModel model)
        {
            try
            {
                if (model == null)
                {
                    _logger.LogWarning("UploadFile called with null model");
                    return BadRequest("Upload data is missing.");
                }
                if (string.IsNullOrEmpty(model.SessionId))
                {
                    _logger.LogWarning("UploadFile called with missing SessionId");
                    return BadRequest("SessionId is required.");
                }
                if (model.File == null)
                {
                    _logger.LogWarning("UploadFile called with missing file");
                    return BadRequest("File is required.");
                }

                var session = await _db.UploadSessions.FindAsync(model.SessionId);
                if (session == null)
                {
                    _logger.LogWarning("UploadFile called with invalid session: {SessionId}", model.SessionId);
                    return BadRequest("Invalid session.");
                }
                var uploadDir = Path.Combine("Uploads", model.SessionId);
                Directory.CreateDirectory(uploadDir);

                var filePath = Path.Combine(uploadDir, $"{model.FileIndex}_{model.File.FileName}");
                // Check disk space before saving
                if (!HasEnoughDiskSpace(model.File.Length, uploadDir))
                {
                    _logger.LogError("Insufficient disk space for file upload: {FileName}", model.File.FileName);
                    return StatusCode(507, "Insufficient disk space.");
                }
                using (var stream = System.IO.File.Create(filePath))
                {
                    await model.File.CopyToAsync(stream);
                }
                var uploadedFile = new UploadedFile
                {
                    SessionId = model.SessionId,
                    FileIndex = model.FileIndex,
                    FileName = model.File.FileName,
                    UploadedAt = DateTime.UtcNow
                };
                _db.UploadedFiles.Add(uploadedFile);
                await _db.SaveChangesAsync();

                _logger.LogInformation("File uploaded: {FileName} (Index: {FileIndex}) for session {SessionId}", model.File.FileName, model.FileIndex, model.SessionId);
                return Ok(new { filePath });
            }
            catch (DbUpdateException dbEx)
            {
                _logger.LogError(dbEx, "Database error during UploadFile");
                return StatusCode(500, $"Database error: {dbEx.Message}");
            }
            catch (IOException ioEx)
            {
                _logger.LogError(ioEx, "File system error during UploadFile");
                return StatusCode(500, $"File system error: {ioEx.Message}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during UploadFile");
                return StatusCode(500, $"Unexpected error: {ex.Message}");
            }
        }

        [HttpGet("status")]
        public IActionResult GetStatus([FromQuery] string sessionId)
        {
            try
            {
                if (string.IsNullOrEmpty(sessionId))
                {
                    _logger.LogWarning("GetStatus called with missing SessionId");
                    return BadRequest("SessionId is required.");
                }
                var uploaded = _db.UploadedFiles
                    .Where(f => f.SessionId == sessionId)
                    .Select(f => f.FileIndex)
                    .ToArray();


                if (!uploaded.Any())
                {
                    _logger.LogWarning("GetStatus called for invalid session or no files uploaded: {SessionId}", sessionId);
                    return BadRequest("Invalid session or no files uploaded.");
                }

                _logger.LogInformation("GetStatus called for session {SessionId}: {Count} files uploaded", sessionId, uploaded.Length);
                return Ok(new { uploadedFiles = uploaded });
            }
            catch (DbUpdateException dbEx)
            {
                _logger.LogError(dbEx, "Database error during GetStatus");
                return StatusCode(500, $"Database error: {dbEx.Message}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during GetStatus");
                return StatusCode(500, $"Unexpected error: {ex.Message}");
            }

        }
    }
}