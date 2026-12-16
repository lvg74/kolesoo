using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KoleSO.Models
{
    public class OrderItem
    {
        public int OrderItemID { get; set; }
        public int? OrderID { get; set; }
        public int? ProductID { get; set; }
        public string ProductName { get; set; }    // для отображения
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal => Quantity * UnitPrice;
        public string ImagePath => $"/Images/{ProductID}.png";
    }
}