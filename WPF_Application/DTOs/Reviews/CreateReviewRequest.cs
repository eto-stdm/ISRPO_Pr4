using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WPF_Application.DTOs.Reviews
{
    public class CreateReviewRequest
    {
        public int Rating { get; set; }
        public string Comment { get; set; } = "";
    }
}
