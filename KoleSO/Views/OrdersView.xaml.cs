using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Data.SqlClient;
using KoleSO.Models;

namespace KoleSO.Views
{
    public partial class OrdersView : UserControl
    {
        private string _role;
        private int _userId;

        // Обновленный конструктор
        public OrdersView(string role = "Admin", int userId = 0)
        {
            InitializeComponent();
            _role = role;
            _userId = userId;
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            LoadOrders();
        }

        private void LoadOrders()
        {
            var list = new List<Order>();

            string sql = @"
                SELECT o.OrderID, o.OrderDate, 
                       c.FullName AS CustomerName, 
                       e.FullName AS EmployeeName, 
                       o.TotalAmount
                FROM Orders o
                LEFT JOIN Customers c ON c.CustomerID = o.CustomerID
                LEFT JOIN Employees e ON e.EmployeeID = o.EmployeeID";

            // Если зашел клиент — фильтруем только его заказы
            if (_role == "Client")
            {
                sql += " WHERE o.CustomerID = @userId";
            }

            sql += " ORDER BY o.OrderDate DESC";

            using (var conn = DB.GetConnection())
            {
                conn.Open();
                using (var cmd = new SqlCommand(sql, conn))
                {
                    if (_role == "Client")
                        cmd.Parameters.AddWithValue("@userId", _userId);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new Order
                            {
                                OrderID = reader.GetInt32(0),
                                OrderDate = reader.GetDateTime(1),
                                CustomerName = reader.IsDBNull(2) ? "Гость" : reader.GetString(2),
                                EmployeeName = reader.IsDBNull(3) ? "Не указан" : reader.GetString(3),
                                TotalAmount = reader.GetDecimal(4)
                            });
                        }
                    }
                }
            }

            OrdersGrid.ItemsSource = list;
            StatusText.Text = _role == "Client" ? $"Ваших заказов: {list.Count}" : $"Всего заказов: {list.Count}";
        }

        // Двойной клик по заказу — открываем состав
        private void OrdersGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (OrdersGrid.SelectedItem is Order selectedOrder)
            {
                // Передаем true, если текущая роль Админ
                bool isAdmin = (_role == "Admin");

                var detailsWindow = new OrderDetailsWindow(selectedOrder.OrderID, isAdmin);
                detailsWindow.Owner = Window.GetWindow(this);

                // После закрытия окна обновляем список заказов (вдруг удалили позицию и сумма изменилась)
                detailsWindow.ShowDialog();
                LoadOrders();
            }
        }
    }
}