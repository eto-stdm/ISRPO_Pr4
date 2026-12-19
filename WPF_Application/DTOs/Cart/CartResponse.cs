using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WPF_Application.DTOs.Cart
{
    public class CartResponse
    {
        public List<CartItemDto> Items { get; set; } = new List<CartItemDto>();
        public decimal TotalSum { get; set; }
    }
}
