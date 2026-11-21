namespace CMIBills.AuthServer.Services.Dtos
{
    public class TerminalResetPasswordDto
    {
        public string UserId { get; set; } = default!;
        public string ChangePasswordToken { get; set; } = default!;
        public string OldPassword { get; set; } = default!;
        public string NewPassword { get; set; } = default!;
    }
}
