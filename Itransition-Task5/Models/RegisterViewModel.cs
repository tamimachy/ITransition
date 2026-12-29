using System.ComponentModel.DataAnnotations;

namespace Task5.Models;

public class RegisterViewModel
{
    [Required, StringLength(100)]
    public string Name { get; set; } = "";
    
    [StringLength(100), Display(Name = "Job title, company (optional)")]
    public string? JobTitle { get; set; }

    [Required, EmailAddress, StringLength(256), Display(Name = "E-mail")]
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";
}