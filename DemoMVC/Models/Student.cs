using System.ComponentModel.DataAnnotations;

namespace DemoMVC.Models;

public class Student
{
    [Key]
    [StringLength(32)]
    public string StudentCode { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    [StringLength(100)]
    public string? ClassName { get; set; }

    [StringLength(150)]
    public string? Major { get; set; }

    public ICollection<ExamResult> ExamResults { get; set; } = new List<ExamResult>();
}
