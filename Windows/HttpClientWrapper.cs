using System;
using System.Net.Http;
using System.Threading.Tasks;

namespace MDMFixToolClone
{
    /// <summary>
    /// Klien HTTP untuk berkomunikasi dengan server aktivasi / verifikasi lisensi.
    /// MDMFixTool asli memakai WinHTTP (WinHttpGetIEProxyConfigForCurrentUser, dll.).
    /// Di sini digunakan System.Net.Http untuk kesederhanaan dan keandalan.
    /// </summary>
    public class HttpClientWrapper : IDisposable
    {
        private readonly HttpClient _client;

        public HttpClientWrapper()
        {
            _client = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(30)
            };
            _client.DefaultRequestHeaders.UserAgent.ParseAdd("MDMFixToolClone/1.1.0.1");
        }

        public async Task<string> GetAsync(string url)
        {
            var resp = await _client.GetAsync(url);
            resp.EnsureSuccessStatusCode();
            return await resp.Content.ReadAsStringAsync();
        }

        public async Task<string> PostAsync(string url, string jsonBody)
        {
            var content = new StringContent(jsonBody, System.Text.Encoding.UTF8, "application/json");
            var resp = await _client.PostAsync(url, content);
            resp.EnsureSuccessStatusCode();
            return await resp.Content.ReadAsStringAsync();
        }

        public void Dispose()
        {
            _client.Dispose();
        }
    }
}
