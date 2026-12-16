using System;
using System.IO;

namespace KoleSO.Models
{
    public class Product
    {
        public int ProductID { get; set; }
        public string Name { get; set; }
        public int? CategoryID { get; set; }
        public string CategoryName { get; set; }
        public int? BrandID { get; set; }
        public string BrandName { get; set; }
        public decimal Price { get; set; }
        public int StockQty { get; set; }
        public string Description { get; set; } // НОВОЕ ПОЛЕ

        public bool HasDiscount { get; set; }
        public decimal DiscountPrice { get; set; }

        public string ImagePath => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", $"{ProductID}.png");
    }
}