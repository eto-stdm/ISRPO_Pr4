using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WPF_Application.DTOs.Products
{
    public class ProductDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public decimal Price { get; set; }
        public string Description { get; set; } = "";
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = "";
        public string ImagePath { get; set; } = "";
        public int StockCount { get; set; }
        public int? PackageQuantity { get; set; }
        public bool IsAvailable { get; set; }
        public double AverageRating { get; set; }
        public int ReviewsCount { get; set; }

        public bool CanBuy => IsAvailable && StockCount > 0;
        public string ImageFullPath =>
            string.IsNullOrWhiteSpace(ImagePath)
                ? ""
                : (ImagePath.StartsWith("http")
                    ? ImagePath
                    : $"{Core.BaseUrl.TrimEnd('/')}/{ImagePath.TrimStart('/')}");
    }
}
