using System.ComponentModel.DataAnnotations;

namespace DemoMVC.Models;

public class ExamSession
{
    public int Id { get; set; }

    [Required]
    [StringLength(150)]
    public string SessionName { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    public DateOnly ExamDate { get; set; }

    public CertificateType CertificateType { get; set; }

    public decimal PassingScore { get; set; }

    public ICollection<ExamResult> ExamResults { get; set; } = new List<ExamResult>();
}
