using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace WPF_Application.DTOs.Auth
{
    public class UserProfileResponse
    {
        public string Id { get; set; } = "";
        public string Login { get; set; } = "";
        public string Role { get; set; } = "";
    }
}
