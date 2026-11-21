namespace CMIBills.AuthServer.Services
{
    public class TerminalClientTypeProvider
    {
        private readonly IConfiguration _configuration;

        public TerminalClientTypeProvider(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string GetClientType()
        {
            return _configuration["Authentication:ClientTypes:Terminal"] ?? "ClassicPOS";
        }
    }
}
