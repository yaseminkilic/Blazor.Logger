namespace BlazorApp.Logger.Client.Common
{
    public class ClientHeaderHandler : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            request.Headers.Add("X-Client", "BlazorClient");
            return await base.SendAsync(request, cancellationToken);
        }
    }
}
