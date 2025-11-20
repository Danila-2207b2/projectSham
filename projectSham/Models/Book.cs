using System.ComponentModel.DataAnnotations;

namespace projectSham.Models;

public class Book
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(120)]
    public string Author { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public BookStatus Status { get; set; } = BookStatus.Available;

    public int? IssuedToUserId { get; set; }
    public User? IssuedToUser { get; set; }
}

