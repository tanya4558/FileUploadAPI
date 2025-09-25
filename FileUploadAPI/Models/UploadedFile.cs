namespace FileUploadAPI.Models
{
    public class UploadedFile
    {
        public int Id { get; set; }
        public string SessionId { get; set; }
        public int FileIndex { get; set; }
        public string FileName { get; set; }
        public DateTime UploadedAt { get; set; }

        public UploadSession Session { get; set; }
    }
}
