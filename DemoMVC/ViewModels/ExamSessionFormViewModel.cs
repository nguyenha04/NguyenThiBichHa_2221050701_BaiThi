using System.ComponentModel.DataAnnotations;
using DemoMVC.Models;

namespace DemoMVC.ViewModels;

public sealed class ExamSessionFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên đợt thi.")]
    [StringLength(150, ErrorMessage = "Tên đợt thi không được vượt quá 150 ký tự.")]
    public string SessionName { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    public DateOnly ExamDate { get; set; }

    [EnumDataType(typeof(CertificateType), ErrorMessage = "Vui lòng chọn loại chứng chỉ hợp lệ.")]
    public CertificateType CertificateType { get; set; }

    [Range(typeof(decimal), "0", "990", ErrorMessage = "Điểm đạt phải lớn hơn hoặc bằng 0.")]
    public decimal PassingScore { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ExamDate == default)
        {
            yield return new ValidationResult(
                "Vui lòng chọn ngày thi.",
                new[] { nameof(ExamDate) });
        }

        var maximum = CertificateType switch
        {
            CertificateType.TOEIC => 990m,
            CertificateType.IELTS => 9m,
            CertificateType.VSTEP => 10m,
            _ => -1m
        };

        if (maximum < 0)
        {
            yield return new ValidationResult(
                "Vui lòng chọn loại chứng chỉ hợp lệ.",
                new[] { nameof(CertificateType) });
        }
        else if (PassingScore > maximum)
        {
            yield return new ValidationResult(
                $"Điểm đạt tối đa cho chứng chỉ này là {maximum}.",
                new[] { nameof(PassingScore) });
        }
    }
}
