namespace CMIBills.AuthServer.Services
{
    public class SoftPosClientTypeProvider
    {
        private readonly IConfiguration _configuration;

        public SoftPosClientTypeProvider(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string GetClientType()
        {
            return _configuration["Authentication:ClientTypes:SoftPos"] ?? "SoftPOS";
        }
    }
}
