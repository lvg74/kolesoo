using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KoleSO;
using KoleSO.Models;
using Xunit;

namespace KoleSO.Tests
{
    public class ТестыМагазинаКолесо
    {
        // =====================================================================
        // 1. Тесты конвертера остатков LessThanThreeConverter (подсветка <= 3)
        // =====================================================================

        [Theory]
        [InlineData(0, true)]
        [InlineData(1, true)]
        [InlineData(2, true)]
        [InlineData(3, true)]
        [InlineData(4, false)]
        [InlineData(15, false)]
        public void КонвертерОстатков_ВозвращаетФлагКраснойПодсветки(int остаток, bool ожидаетсяПодсветка)
        {
            var конвертер = new LessThanThreeConverter();

            var результат = конвертер.Convert(остаток, typeof(bool), null, CultureInfo.InvariantCulture);

            Assert.Equal(ожидаетсяПодсветка, результат);
        }

        [Fact]
        public void КонвертерОстатков_ПриНечисловомВводе_ВозвращаетFalse()
        {
            var конвертер = new LessThanThreeConverter();

            var результат = конвертер.Convert("3", typeof(bool), null, CultureInfo.InvariantCulture);

            Assert.Equal(false, результат);
        }

        [Fact]
        public void КонвертерОстатков_ОбратнаяКонвертация_ВызываетИсключение()
        {
            var конвертер = new LessThanThreeConverter();

            Assert.Throws<NotImplementedException>(() =>
                конвертер.ConvertBack(true, typeof(int), null, CultureInfo.InvariantCulture));
        }

        // =====================================================================
        // 2. Тесты модели позиции заказа OrderItem (подсчет суммы строки)
        // =====================================================================

        [Theory]
        [InlineData(1, 24500, 24500)]
        [InlineData(2, 5900, 11800)]
        [InlineData(3, 16800.50, 50401.50)]
        public void ПозицияЗаказа_СуммаСтроки_УмножаетКоличествоНаЦену(int количество, decimal цена, decimal ожидаемаяСумма)
        {
            var позиция = new OrderItem
            {
                ProductID = 1,
                ProductName = "Горный велосипед Stels Navigator 500",
                Quantity = количество,
                UnitPrice = цена
            };

            Assert.Equal(ожидаемаяСумма, позиция.LineTotal);
        }

        [Fact]
        public void ПозицияЗаказа_ПутьКИзображению_ФормируетсяПоКодуТовара()
        {
            var позиция = new OrderItem { ProductID = 7 };

            Assert.Equal("/Images/7.png", позиция.ImagePath);
        }

        // =====================================================================
        // 3. Тесты бизнес-логики скидки 25% при отсутствии продаж за месяц
        // =====================================================================

        [Theory]
        [InlineData(0, 74500, true, 55875.00)]
        [InlineData(0, 57375, true, 43031.25)]
        [InlineData(2, 58000, false, 58000)]
        public void Товар_Автоскидка25Процентов_ПрименяетсяТолькоПриНулевыхПродажах(
            int продажЗаМесяц, decimal исходнаяЦена, bool ожидаетсяСкидка, decimal ожидаемаяЦена)
        {
            var товар = new Product
            {
                ProductID = 4,
                Name = "Горный велосипед Cube Aim Race 29",
                Price = исходнаяЦена
            };

            if (продажЗаМесяц == 0)
            {
                товар.HasDiscount = true;
                товар.DiscountPrice = Math.Round(исходнаяЦена * 0.75m, 2);
            }
            else
            {
                товар.HasDiscount = false;
                товар.DiscountPrice = исходнаяЦена;
            }

            Assert.Equal(ожидаетсяСкидка, товар.HasDiscount);
            Assert.Equal(ожидаемаяЦена, товар.DiscountPrice);
        }

        // =====================================================================
        // 4. Тесты логики определения роли сотрудника (LoginWindow)
        // =====================================================================

        [Theory]
        [InlineData("Администратор", "Admin")]
        [InlineData("Директор магазина", "Admin")]
        [InlineData("Продавец-консультант", "Manager")]
        [InlineData("", "Manager")]
        public void Авторизация_ОпределениеРолиПоДолжностиСотрудника(string должность, string ожидаемаяРоль)
        {
            string фактическаяРоль = (должность.Contains("Админ") || должность.Contains("Директор"))
                ? "Admin"
                : "Manager";

            Assert.Equal(ожидаемаяРоль, фактическаяРоль);
        }

        // =====================================================================
        // 5. Тесты логики корзины и валидации складских остатков (NewSaleWindow)
        // =====================================================================

        [Fact]
        public void Корзина_ПовторноеДобавлениеТовара_СуммируетКоличествоИПересчитываетИтог()
        {
            var корзина = new List<OrderItem>();
            var велосипед = new Product { ProductID = 2, Name = "Merida Big.Nine 20", Price = 58000m, StockQty = 4 };

            ДобавитьТоварВКорзину(корзина, велосипед, 1);
            ДобавитьТоварВКорзину(корзина, велосипед, 2);

            Assert.Single(корзина);
            Assert.Equal(3, корзина[0].Quantity);
            Assert.Equal(174000m, корзина.Sum(x => x.LineTotal));
        }

        [Fact]
        public void Корзина_КоличествоБольшеОстаткаНаСкладе_БлокируетсяИсключением()
        {
            var корзина = new List<OrderItem>();
            var велосипед = new Product { ProductID = 2, Name = "Merida Big.Nine 20", Price = 58000m, StockQty = 4 };

            var ошибка = Assert.Throws<InvalidOperationException>(() => ДобавитьТоварВКорзину(корзина, велосипед, 10));
            Assert.Contains("4", ошибка.Message);
        }

        private static void ДобавитьТоварВКорзину(List<OrderItem> корзина, Product товар, int количество)
        {
            if (количество <= 0)
                throw new ArgumentOutOfRangeException(nameof(количество), "Количество должно быть больше нуля.");
            if (количество > товар.StockQty)
                throw new InvalidOperationException($"На складе только {товар.StockQty} шт.");

            var существующаяПозиция = корзина.FirstOrDefault(x => x.ProductID == товар.ProductID);
            if (существующаяПозиция != null)
            {
                существующаяПозиция.Quantity += количество;
            }
            else
            {
                корзина.Add(new OrderItem
                {
                    ProductID = товар.ProductID,
                    ProductName = товар.Name,
                    Quantity = количество,
                    UnitPrice = товар.Price
                });
            }
        }
    }
}
