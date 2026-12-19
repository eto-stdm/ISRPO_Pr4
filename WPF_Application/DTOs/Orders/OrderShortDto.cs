using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WPF_Application.DTOs.Orders
{
    public class OrderShortDto
    {
        public int Id { get; set; }
        public DateTime OrderDate { get; set; }
        public string Status { get; set; } = "";
        public string DeliveryType { get; set; } = "";
        public string PickupPoint { get; set; }
        public string DeliveryAddress { get; set; }
        public decimal TotalSum { get; set; }
        public string UserLogin { get; set; }
        public string DateText => OrderDate.ToString("dd.MM.yyyy HH:mm");
    }
}
