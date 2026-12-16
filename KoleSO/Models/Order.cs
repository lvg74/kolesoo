using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System;

namespace KoleSO.Models
{
    public class Order
    {
        public int OrderID { get; set; }
        public DateTime OrderDate { get; set; }
        public int? CustomerID { get; set; }
        public string CustomerName { get; set; }   // для отображения
        public int? EmployeeID { get; set; }
        public string EmployeeName { get; set; }   // для отображения
        public decimal TotalAmount { get; set; }
    }
}