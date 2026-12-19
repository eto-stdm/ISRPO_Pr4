using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;

namespace WPF_Application
{
    public static class Core
    {
        public const string BaseUrl = "http://localhost:5124/";

        public static HttpClient http = new HttpClient
        {
            BaseAddress = new Uri(BaseUrl)
        };

        public static string Token { get; set; }
        public static string Role { get; set; }
        public static string Login { get; set; }

        public static void SetAuth(string token)
        {
            Token = token;
            http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }

        public static void ClearAuth()
        {
            Token = null;
            Role = null;
            Login = null;
            http.DefaultRequestHeaders.Authorization = null;
        }
    }
}
