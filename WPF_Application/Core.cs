using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;

namespace WPF_Application
{
    internal class Core
    {
        public static readonly HttpClient http = new HttpClient
        {
            //BaseAddress = new Uri("http://localhost:порт/")
        };

        public static string Token { get; set; }

        public static void SetToken(string token)
        {
            Token = token;
            if (!string.IsNullOrEmpty(token))
            {
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
            else
            {
                http.DefaultRequestHeaders.Authorization = null;
            }
        }
    }
}
