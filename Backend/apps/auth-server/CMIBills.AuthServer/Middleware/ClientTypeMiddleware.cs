using CMIBills.AuthServer.Services;

namespace CMIBills.AuthServer.Middleware
{
    public class ClientTypeMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ClientTypeMiddleware> _logger;

        public ClientTypeMiddleware(RequestDelegate next, ILogger<ClientTypeMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context, IClientTypeContext clientTypeContext)
        {
            if (context.Request.Path == "/connect/token" && context.Request.Method == "POST")
            {
                // Read the form data to extract client_type parameter
                context.Request.EnableBuffering();
                var body = await new StreamReader(context.Request.Body).ReadToEndAsync();
                context.Request.Body.Position = 0;

                if (!string.IsNullOrEmpty(body))
                {
                    var parameters = ParseFormData(body);
                    if (parameters.TryGetValue("client_type", out var clientType) && !string.IsNullOrEmpty(clientType))
                    {
                        clientTypeContext.CurrentClientType = clientType;
                        _logger.LogInformation(
                            "=== MIDDLEWARE === Set clientType from token request: ClientType='{ClientType}' (Context Instance: {ContextId})",
                            clientType, clientTypeContext.GetHashCode());
                    }
                }
            }

            await _next(context);
        }

        private Dictionary<string, string> ParseFormData(string body)
        {
            var parameters = new Dictionary<string, string>();
            var pairs = body.Split('&');
            foreach (var pair in pairs)
            {
                var keyValue = pair.Split('=');
                if (keyValue.Length == 2)
                {
                    var key = Uri.UnescapeDataString(keyValue[0]);
                    var value = Uri.UnescapeDataString(keyValue[1]);
                    parameters[key] = value;
                }
            }
            return parameters;
        }
    }
}
