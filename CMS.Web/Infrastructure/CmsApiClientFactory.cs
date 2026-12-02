// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Singleton HttpClient factory and ServicePoint connection lease configuration for CMS.Api BFF calls.

using System;
using System.Configuration;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;

namespace CMS.Web.Infrastructure
{
    public static class CmsApiClientFactory
    {
        private static readonly Lazy<HttpClient> SharedClient = new Lazy<HttpClient>(CreateClient);

        public static HttpClient Instance => SharedClient.Value;

        public static Uri GetApiBaseUri()
        {
            string configured = ConfigurationManager.AppSettings["CmsApiBaseUrl"];
            if (string.IsNullOrWhiteSpace(configured))
            {
                configured = "https://localhost:7145/";
            }

            if (!configured.EndsWith("/", StringComparison.Ordinal))
            {
                configured += "/";
            }

            return new Uri(configured, UriKind.Absolute);
        }

        public static void ConfigureServicePoint()
        {
            Uri baseUri = GetApiBaseUri();
            ServicePoint sp = ServicePointManager.FindServicePoint(baseUri);
            sp.ConnectionLeaseTimeout = 120000;
        }

        private static HttpClient CreateClient()
        {
            Uri baseUri = GetApiBaseUri();
            ConfigureServicePoint();

            HttpClientHandler transportHandler = new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
            };

            SingleFlightTokenDelegatingHandler authHandler = new SingleFlightTokenDelegatingHandler(
                InMemoryTokenVault.Shared,
                baseUri,
                innerHandler: transportHandler);

            HttpClient client = new HttpClient(authHandler, disposeHandler: true)
            {
                BaseAddress = baseUri,
                Timeout = TimeSpan.FromSeconds(30)
            };

            client.DefaultRequestHeaders.Accept.Clear();
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            return client;
        }
    }
}
