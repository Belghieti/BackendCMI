using System.ComponentModel.DataAnnotations;

namespace CMIBills.AuthServer.Services.Dtos
{
    public class TerminalLoginRequestDto
    {
        [Required]
        [StringLength(256)]
        public string UserName { get; set; }

        [Required]
        [StringLength(128)]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        public bool RememberMe { get; set; }

    }
}
