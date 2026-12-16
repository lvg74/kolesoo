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
    public partial class CustomersView : UserControl
    {
        public CustomersView()
        {
            InitializeComponent();
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            LoadCustomers();
        }

        private void LoadCustomers()
        {
            var list = new List<Customer>();
            using (var conn = DB.GetConnection())
            {
                conn.Open();
                using (var cmd = new SqlCommand("SELECT CustomerID, FullName, Phone, Email FROM Customers ORDER BY FullName", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new Customer
                        {
                            CustomerID = reader.GetInt32(0),
                            FullName = reader.GetString(1),
                            Phone = reader.IsDBNull(2) ? "" : reader.GetString(2),
                            Email = reader.IsDBNull(3) ? "" : reader.GetString(3)
                        });
                    }
                }
            }
            CustomersGrid.ItemsSource = list;
            StatusText.Text = $"Всего клиентов: {list.Count}";
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadCustomers();
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            var editWindow = new CustomerEditWindow();
            editWindow.Owner = Window.GetWindow(this);
            if (editWindow.ShowDialog() == true)
            {
                LoadCustomers();
            }
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            if (CustomersGrid.SelectedItem is Customer selectedCustomer)
            {
                var editWindow = new CustomerEditWindow(selectedCustomer);
                editWindow.Owner = Window.GetWindow(this);
                if (editWindow.ShowDialog() == true)
                {
                    LoadCustomers();
                }
            }
            else
            {
                MessageBox.Show("Выберите клиента для редактирования.");
            }
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (CustomersGrid.SelectedItem is Customer selectedCustomer)
            {
                var result = MessageBox.Show($"Удалить клиента '{selectedCustomer.FullName}'?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (result == MessageBoxResult.Yes)
                {
                    using (var conn = DB.GetConnection())
                    {
                        conn.Open();
                        using (var cmd = new SqlCommand("DELETE FROM Customers WHERE CustomerID = @id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", selectedCustomer.CustomerID);
                            try
                            {
                                cmd.ExecuteNonQuery();
                                LoadCustomers();
                            }
                            catch (SqlException)
                            {
                                MessageBox.Show("Нельзя удалить клиента, так как у него есть оформленные заказы! Сначала удалите его заказы (или оставьте клиента в покое).");
                            }
                        }
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите клиента для удаления.");
            }
        }
    }
}
