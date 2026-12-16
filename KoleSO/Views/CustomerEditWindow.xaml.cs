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
    public partial class CustomerEditWindow : Window
    {
        private int? _customerId; // null = добавление, число = редактирование

        // Для ДОБАВЛЕНИЯ
        public CustomerEditWindow()
        {
            InitializeComponent();
            _customerId = null;
            Title = "Добавление клиента";
        }

        // Для РЕДАКТИРОВАНИЯ
        public CustomerEditWindow(Customer customer)
        {
            InitializeComponent();
            _customerId = customer.CustomerID;
            Title = "Редактирование клиента";

            NameBox.Text = customer.FullName;
            PhoneBox.Text = customer.Phone;
            EmailBox.Text = customer.Email;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameBox.Text))
            {
                MessageBox.Show("ФИО обязательно для заполнения!");
                return;
            }

            using (var conn = DB.GetConnection())
            {
                conn.Open();
                string sql;

                if (_customerId == null) // INSERT
                {
                    sql = "INSERT INTO Customers (FullName, Phone, Email) VALUES (@name, @phone, @email)";
                }
                else // UPDATE
                {
                    sql = "UPDATE Customers SET FullName=@name, Phone=@phone, Email=@email WHERE CustomerID=@id";
                }

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@name", NameBox.Text);
                    // Обрабатываем пустые поля (передаем NULL в базу)
                    cmd.Parameters.AddWithValue("@phone", string.IsNullOrWhiteSpace(PhoneBox.Text) ? (object)DBNull.Value : PhoneBox.Text);
                    cmd.Parameters.AddWithValue("@email", string.IsNullOrWhiteSpace(EmailBox.Text) ? (object)DBNull.Value : EmailBox.Text);

                    if (_customerId != null)
                        cmd.Parameters.AddWithValue("@id", _customerId.Value);

                    cmd.ExecuteNonQuery();
                }
            }

            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}