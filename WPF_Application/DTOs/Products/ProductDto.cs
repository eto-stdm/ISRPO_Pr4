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
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string Description { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string ImagePath { get; set; } = string.Empty;
        public int StockCount { get; set; }
        public int? PackageQuantity { get; set; }
        public bool IsAvailable { get; set; }
        public double AverageRating { get; set; }
        public int ReviewsCount { get; set; }

        // Путь к картинке в папке Images WPF-проекта (Build Action = Resource)
        public string ImageFullPath => string.IsNullOrWhiteSpace(ImagePath)
            ? "/Images/placeholder.png"
            : $"/Images/{ImagePath}";

        // Товар можно купить, только если он доступен и есть на складе
        public bool CanBuy => IsAvailable && StockCount > 0;
    }
}
