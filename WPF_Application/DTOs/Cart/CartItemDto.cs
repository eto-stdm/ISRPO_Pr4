using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WPF_Application.DTOs.Cart
{
    public class CartItemDto
    {
        public int ProductID { get; set; }
        public string Name { get; set; } = "";
        public decimal Price { get; set; }
        public string ImagePath { get; set; } = "";
        public int Quantity { get; set; }
        public decimal ItemTotal { get; set; }
        public bool IsAvailable { get; set; }
        public int StockCount { get; set; }
        public string ImageFullPath =>
            string.IsNullOrWhiteSpace(ImagePath) ? "" : $"{Core.BaseUrl.TrimEnd('/')}/{ImagePath.TrimStart('/')}";
    }
}
