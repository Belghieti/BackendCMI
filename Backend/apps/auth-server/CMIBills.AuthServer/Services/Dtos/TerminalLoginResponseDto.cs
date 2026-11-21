namespace CMIBills.AuthServer.Services.Dtos
{
    public class TerminalLoginResponseDto
    {
        public bool HasAccess { get; set; }         
        public bool IsFirstLogin { get; set; }   
        public string AccessToken { get; set; }
        public int ExpiresIn { get; set; }
        public string TokenType { get; set; }
        public string UserId { get; set; }    
        public string ChangePasswordToken { get; set; }
    }
}
