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
using System.Windows.Shapes;
using System.Data.SqlClient;
using KoleSO.Models;

namespace KoleSO
{
    public partial class NewSaleWindow : Window
    {
        private List<OrderItem> _cart = new List<OrderItem>();
        private string _role;
        private int _userId;

        public NewSaleWindow(string role = "Admin", int userId = 0)
        {
            InitializeComponent();
            _role = role;
            _userId = userId;

            LoadComboBoxes();
            LoadProducts();

            if (_role == "Client")
            {
                ClientCombo.Visibility = Visibility.Collapsed;

                if (ClientCombo.ItemsSource is List<Customer> clients)
                {
                    var me = clients.FirstOrDefault(c => c.CustomerID == _userId);
                    if (me != null) ClientCombo.SelectedItem = me;
                }

                if (EmployeeCombo.Items.Count > 0) EmployeeCombo.SelectedIndex = 0;
                EmployeeCombo.IsEnabled = false; 
            }
        }

        private void LoadComboBoxes()
        {
            using (var conn = DB.GetConnection())
            {
                conn.Open();
                // Клиенты
                var clients = new List<Customer>();
                using (var cmd = new SqlCommand("SELECT CustomerID, FullName FROM Customers", conn))
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) clients.Add(new Customer { CustomerID = r.GetInt32(0), FullName = r.GetString(1) });
                ClientCombo.ItemsSource = clients;

                // Сотрудники
                var employees = new List<Employee>();
                using (var cmd = new SqlCommand("SELECT EmployeeID, FullName FROM Employees", conn))
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) employees.Add(new Employee { EmployeeID = r.GetInt32(0), FullName = r.GetString(1) });
                EmployeeCombo.ItemsSource = employees;
            }
        }

        private void LoadProducts()
        {
            var list = new List<Product>();
            using (var conn = DB.GetConnection())
            {
                conn.Open();
                using (var cmd = new SqlCommand("SELECT ProductID, Name, Price, StockQty FROM Products WHERE StockQty > 0", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                        list.Add(new Product
                        {
                            ProductID = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            Price = reader.GetDecimal(2),
                            StockQty = reader.GetInt32(3)
                        });
                }
            }
            ProductsGrid.ItemsSource = list;
        }

        // Добавление в корзину
        private void AddToCart_Click(object sender, RoutedEventArgs e)
        {
            if (!(ProductsGrid.SelectedItem is Product selectedProduct))
            {
                MessageBox.Show("Выберите товар из каталога!");
                return;
            }

            if (!int.TryParse(QtyBox.Text, out int qty) || qty <= 0)
            {
                MessageBox.Show("Введите корректное количество.");
                return;
            }

            if (qty > selectedProduct.StockQty)
            {
                MessageBox.Show($"На складе только {selectedProduct.StockQty} шт.");
                return;
            }

            // Проверяем, есть ли уже этот товар в корзине
            var existingItem = _cart.FirstOrDefault(x => x.ProductID == selectedProduct.ProductID);
            if (existingItem != null)
            {
                existingItem.Quantity += qty; // Увеличиваем количество
            }
            else
            {
                _cart.Add(new OrderItem
                {
                    ProductID = selectedProduct.ProductID,
                    ProductName = selectedProduct.Name,
                    Quantity = qty,
                    UnitPrice = selectedProduct.Price
                });
            }

            UpdateCartUI();
            QtyBox.Text = "1"; // Сбрасываем счетчик
        }

        private void UpdateCartUI()
        {
            CartGrid.ItemsSource = null;
            CartGrid.ItemsSource = _cart;
            TotalText.Text = $"Итого: {_cart.Sum(x => x.LineTotal):# ###} ₽";
        }

        // ГЛАВНЫЙ МЕТОД: ОФОРМЛЕНИЕ ПРОДАЖИ
        private void Checkout_Click(object sender, RoutedEventArgs e)
        {
            int customerId = 0;
            if (_role == "Client")
                customerId = _userId; // Клиент оформляет на себя
            else if (ClientCombo.SelectedValue != null)
                customerId = (int)ClientCombo.SelectedValue;
            else
            {
                MessageBox.Show("Выберите клиента!");
                return;
            }

            int employeeId = (int)EmployeeCombo.SelectedValue;

            decimal totalAmount = _cart.Sum(x => x.LineTotal);

            using (var conn = DB.GetConnection())
            {
                conn.Open();
                // Начинаем транзакцию (чтобы если что-то упадет, база не сломалась)
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        // 1. Создаем заказ (Orders)
                        string sqlOrder = @"INSERT INTO Orders (OrderDate, CustomerID, EmployeeID, TotalAmount) 
                                            OUTPUT INSERTED.OrderID 
                                            VALUES (GETDATE(), @cust, @emp, @total)";
                        int newOrderId;
                        using (var cmd = new SqlCommand(sqlOrder, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@cust", ClientCombo.SelectedValue);
                            cmd.Parameters.AddWithValue("@emp", EmployeeCombo.SelectedValue);
                            cmd.Parameters.AddWithValue("@total", totalAmount);
                            newOrderId = (int)cmd.ExecuteScalar(); // Получаем ID нового заказа
                        }

                        // 2. Сохраняем позиции заказа и списываем остатки
                        foreach (var item in _cart)
                        {
                            string sqlItem = @"INSERT INTO OrderItems (OrderID, ProductID, Quantity, UnitPrice) 
                                               VALUES (@oid, @pid, @qty, @price)";
                            using (var cmd = new SqlCommand(sqlItem, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@oid", newOrderId);
                                cmd.Parameters.AddWithValue("@pid", item.ProductID);
                                cmd.Parameters.AddWithValue("@qty", item.Quantity);
                                cmd.Parameters.AddWithValue("@price", item.UnitPrice);
                                cmd.ExecuteNonQuery();
                            }

                            // Списание остатков
                            string sqlStock = "UPDATE Products SET StockQty = StockQty - @qty WHERE ProductID = @pid";
                            using (var cmd = new SqlCommand(sqlStock, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@qty", item.Quantity);
                                cmd.Parameters.AddWithValue("@pid", item.ProductID);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        transaction.Commit(); // Фиксируем изменения
                        MessageBox.Show($"Продажа успешно оформлена! Сумма: {totalAmount:N2} ₽");
                        DialogResult = true;
                        Close();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback(); // Откатываем всё назад при ошибке
                        MessageBox.Show("Ошибка при оформлении: " + ex.Message);
                    }
                }
            }
        }
    }
}
