using System.ComponentModel.DataAnnotations;

namespace Gateway.Dto;



public class AuthenticationDto
{
    [Required]
    public string Password { get; set; } = "";
    [Required]
    public string Email { get; set; } = "";   
}   


public class LoginDto : AuthenticationDto
{
}

public class SignUpDto : AuthenticationDto
{
    public string Username { get; set; } = "";
}