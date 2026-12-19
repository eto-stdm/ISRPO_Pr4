using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WPF_Application.DTOs.Products
{
    public class CreateProductRequest
    {
        public string Name { get; set; }
        public decimal Price { get; set; }
        public string Description { get; set; }
        public int CategoryId { get; set; }
        public string ImagePath { get; set; }
        public int StockCount { get; set; }
        public int? PackageQuantity { get; set; }
        public bool IsAvailable { get; set; }

        public CreateProductRequest()
        {
        }

        public CreateProductRequest(
            string name,
            decimal price,
            string description,
            int categoryId,
            string imagePath,
            int stockCount,
            int? packageQuantity,
            bool isAvailable)
        {
            Name = name;
            Price = price;
            Description = description;
            CategoryId = categoryId;
            ImagePath = imagePath;
            StockCount = stockCount;
            PackageQuantity = packageQuantity;
            IsAvailable = isAvailable;
        }
    }
}
