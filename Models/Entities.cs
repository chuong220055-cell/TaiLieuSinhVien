using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduShareMvc.Models;

public class Faculty
{
    public int Id { get; set; }
    [Required, MaxLength(20)] public string Code { get; set; } = "";
    [Required, MaxLength(150)] public string Name { get; set; } = "";
    [MaxLength(500)] public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public ICollection<Subject> Subjects { get; set; } = new List<Subject>();
}

public class Subject
{
    public int Id { get; set; }
    public int FacultyId { get; set; }
    public Faculty? Faculty { get; set; }
    [Required, MaxLength(20)] public string Code { get; set; } = "";
    [Required, MaxLength(150)] public string Name { get; set; } = "";
    public byte Credits { get; set; } = 3;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public ICollection<Document> Documents { get; set; } = new List<Document>();
}

public class User
{
    public int Id { get; set; }
    [Required, MaxLength(100)] public string FullName { get; set; } = "";
    [Required, EmailAddress, MaxLength(150)] public string Email { get; set; } = "";
    [MaxLength(30)] public string? StudentCode { get; set; }
    [Required, MaxLength(255)] public string PasswordHash { get; set; } = "";
    [Required, MaxLength(20)] public string Role { get; set; } = "student";
    public int? FacultyId { get; set; }
    public Faculty? Faculty { get; set; }
    [Required, MaxLength(20)] public string Status { get; set; } = "active";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class Document
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public int SubjectId { get; set; }
    public Subject? Subject { get; set; }
    [Required, MaxLength(255)] public string Title { get; set; } = "";
    [MaxLength(2000)] public string? Description { get; set; }
    [Required, MaxLength(255)] public string OriginalName { get; set; } = "";
    [Required, MaxLength(255)] public string StoredPath { get; set; } = "";
    [Required, MaxLength(10)] public string FileExt { get; set; } = "pdf";
    [Required, MaxLength(150)] public string MimeType { get; set; } = "application/pdf";
    public long FileSize { get; set; }
    public int Downloads { get; set; }
    [Required, MaxLength(20)] public string Status { get; set; } = "pending";
    [MaxLength(255)] public string? RejectReason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public ICollection<Rating> Ratings { get; set; } = new List<Rating>();

    [NotMapped]
    public double AverageRating => Ratings.Count == 0 ? 0 : Math.Round(Ratings.Average(r => r.Stars), 1);
}

public class DownloadLog
{
    public int Id { get; set; }
    public int DocumentId { get; set; }
    public Document? Document { get; set; }
    public int? UserId { get; set; }
    public DateTime DownloadedAt { get; set; } = DateTime.Now;
}

public class Comment
{
    public int Id { get; set; }
    public int DocumentId { get; set; }
    public Document? Document { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    [Required, MaxLength(1000)] public string Content { get; set; } = "";
    [Required, MaxLength(20)] public string Status { get; set; } = "visible";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class Rating
{
    public int Id { get; set; }
    public int DocumentId { get; set; }
    public Document? Document { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    [Range(1, 5)] public byte Stars { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
