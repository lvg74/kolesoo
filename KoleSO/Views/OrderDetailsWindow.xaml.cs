using System;
using System.Collections.Generic;
using System.Windows;
using System.Data.SqlClient;
using KoleSO.Models;

namespace KoleSO
{
    public partial class OrderDetailsWindow : Window
    {
        private int _orderId;
        private bool _isAdmin;

        // Конструктор теперь принимает isAdmin
        public OrderDetailsWindow(int orderId, bool isAdmin = false)
        {
            InitializeComponent();
            _orderId = orderId;
            _isAdmin = isAdmin;

            HeaderText.Text = $"Состав заказа №{_orderId}";

            // Если админ — показываем кнопку удаления
            if (_isAdmin)
            {
                BtnDeleteItem.Visibility = Visibility.Visible;
            }

            LoadDetails();
        }

        private void LoadDetails()
        {
            var list = new List<OrderItem>();
            decimal totalSum = 0;

            using (var conn = DB.GetConnection())
            {
                conn.Open();

                // Загружаем дату заказа отдельно
                using (var cmd = new SqlCommand("SELECT OrderDate FROM Orders WHERE OrderID = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", _orderId);
                    var dateObj = cmd.ExecuteScalar();
                    if (dateObj != null)
                    {
                        DateTime date = (DateTime)dateObj;
                        DateText.Text = $"(от {date:dd.MM.yyyy HH:mm})";
                    }
                }

                // Загружаем состав
                string sql = @"
                    SELECT oi.OrderItemID, oi.Quantity, oi.UnitPrice, p.Name, p.ProductID
                    FROM OrderItems oi
                    JOIN Products p ON p.ProductID = oi.ProductID
                    WHERE oi.OrderID = @id";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", _orderId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var item = new OrderItem
                            {
                                OrderItemID = reader.GetInt32(0),
                                Quantity = reader.GetInt32(1),
                                UnitPrice = reader.GetDecimal(2),
                                ProductName = reader.GetString(3),
                                ProductID = reader.GetInt32(4)
                            };
                            list.Add(item);
                            totalSum += item.LineTotal;
                        }
                    }
                }
            }

            DetailsGrid.ItemsSource = list;
            TotalText.Text = $"Итого: {totalSum:N2} ₽";
        }

        private void DeleteItem_Click(object sender, RoutedEventArgs e)
        {
            if (DetailsGrid.SelectedItem is OrderItem selectedItem)
            {
                var result = MessageBox.Show($"Удалить товар '{selectedItem.ProductName}' из заказа?",
                    "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    using (var conn = DB.GetConnection())
                    {
                        conn.Open();
                        using (var transaction = conn.BeginTransaction())
                        {
                            try
                            {
                                // 1. Удаляем позицию
                                using (var cmd = new SqlCommand("DELETE FROM OrderItems WHERE OrderItemID = @id", conn, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@id", selectedItem.OrderItemID);
                                    cmd.ExecuteNonQuery();
                                }

                                // 2. Пересчитываем итоговую сумму заказа
                                string updateSql = @"
                                    UPDATE Orders 
                                    SET TotalAmount = ISNULL((SELECT SUM(Quantity * UnitPrice) FROM OrderItems WHERE OrderID = @oid), 0)
                                    WHERE OrderID = @oid";
                                using (var cmd = new SqlCommand(updateSql, conn, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@oid", _orderId);
                                    cmd.ExecuteNonQuery();
                                }

                                transaction.Commit();
                                LoadDetails(); // Обновляем список на экране
                            }
                            catch (Exception ex)
                            {
                                transaction.Rollback();
                                MessageBox.Show("Ошибка при удалении: " + ex.Message);
                            }
                        }
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите позицию для удаления.");
            }
        }
    }
}