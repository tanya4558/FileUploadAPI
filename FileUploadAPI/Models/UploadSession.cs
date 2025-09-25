using System.ComponentModel.DataAnnotations;

namespace FileUploadAPI.Models
{
    public class UploadSession
    {
        [Key]
        public string SessionId { get; set; }
        public int FileCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public ICollection<UploadedFile> UploadedFiles { get; set; }
    }
}
