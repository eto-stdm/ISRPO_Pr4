using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WPF_Application.DTOs.Orders
{
    public class OrderCheckoutRequest
    {
        public int DeliveryTypeId { get; set; }
        public int? PickupPointId { get; set; }
        public string DeliveryAddress { get; set; }
    }
}
