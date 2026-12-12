using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace DotnetToolbox.Helpers
{
    public static class HttpHelper
    {
        public static async Task<bool> IsReachableAsync(string url, int timeoutSeconds = 5)
        {
            try
            {
                var client = new HttpClient { Timeout = TimeSpan.FromSeconds(timeoutSeconds) };
                var response = await client.GetAsync(url);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public static string BuildQueryString(params (string key, string value)[] parameters)
        {
            var sb = new StringBuilder("?");
            for (int i = 0; i < parameters.Length; i++)
            {
                if (i > 0) sb.Append("&");
                sb.Append(Uri.EscapeDataString(parameters[i].key));
                sb.Append("=");
                sb.Append(Uri.EscapeDataString(parameters[i].value));
            }
            return sb.ToString();
        }
    }
}
