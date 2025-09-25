using FileUploadAPI.Models;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace FileUploadAPI.Data
{
    public class FileUploadDbContext: DbContext
    {
        public FileUploadDbContext(DbContextOptions<FileUploadDbContext> options) : base(options) { }

        public DbSet<UploadSession> UploadSessions { get; set; }
        public DbSet<UploadedFile> UploadedFiles { get; set; }
    }
}
