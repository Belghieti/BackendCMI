using System.ComponentModel.DataAnnotations;

namespace CMIBills.AuthServer.Services.Dtos
{
    public class SoftPosLoginRequestDto
    {
        [Required]
        [StringLength(256)]
        public string UserName { get; set; }

        [Required]
        [StringLength(256)]
        public string Password { get; set; }

        [Required]
        [StringLength(256)]
        public string DeviceToken { get; set; }

        [Required]
        [StringLength(256)]
        public string HardwareFingerprint { get; set; }
    }
}
