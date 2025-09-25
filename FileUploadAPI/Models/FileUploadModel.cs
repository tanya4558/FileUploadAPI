namespace FileUploadAPI.Models
{
    public class FileUploadModel
    {
        public string SessionId { get; set; }
        public int FileIndex { get; set; }
        public IFormFile File { get; set; }
    }
}
