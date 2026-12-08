
using System.ComponentModel.DataAnnotations;

namespace TaskApi.DTOs;

public record UpdateProjectRequest(
    [Required]
    [StringLength(100, MinimumLength = 1)]
    string Name
);
