using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs;

public class CreateBedAssignmentRequest
{
    public DateTime From { get; init; }

    public DateTime? To { get; init; }

    [Required]
    public string BedType { get; init; } = string.Empty;

    [Required]
    public string Ward { get; init; } = string.Empty;
}
