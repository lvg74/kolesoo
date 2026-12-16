using System;
using System.Windows;
using System.Data.SqlClient;
using KoleSO.Models;

namespace KoleSO
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Ставим курсор в поле ввода при запуске
            LoginTextBox.Focus();
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            string input = LoginTextBox.Text.Trim();

            if (string.IsNullOrEmpty(input))
            {
                MessageBox.Show("Введите логин!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using (var conn = DB.GetConnection())
            {
                conn.Open();

                // 1. Сначала ищем среди сотрудников
                string empSql = "SELECT EmployeeID, FullName, Position FROM Employees WHERE FullName LIKE @input";
                using (var cmd = new SqlCommand(empSql, conn))
                {
                    cmd.Parameters.AddWithValue("@input", $"%{input}%");
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int empId = reader.GetInt32(0); // Сохраняем ID до закрытия ридера
                            string fullName = reader.GetString(1);
                            string position = reader.IsDBNull(2) ? "" : reader.GetString(2);

                            string role = (position.Contains("Админ") || position.Contains("Директор")) ? "Admin" : "Manager";

                            reader.Close(); // Закрываем перед открытием окна
                            OpenMainWindow(role, empId, fullName);
                            return;
                        }
                    }
                }

                // 2. Если не нашли среди сотрудников, ищем среди клиентов
                string custSql = "SELECT CustomerID, FullName FROM Customers WHERE FullName LIKE @input";
                using (var cmd = new SqlCommand(custSql, conn))
                {
                    cmd.Parameters.AddWithValue("@input", $"%{input}%");
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int custId = reader.GetInt32(0); // Сохраняем ID
                            string fullName = reader.GetString(1);

                            reader.Close();
                            OpenMainWindow("Client", custId, fullName);
                            return;
                        }
                    }
                }
            }

            // Если никого не нашли
            MessageBox.Show("Пользователь с таким логином не найден. Проверьте правильность ввода.",
                "Ошибка авторизации", MessageBoxButton.OK, MessageBoxImage.Error);
            LoginTextBox.Focus();
            LoginTextBox.SelectAll();
        }

        private void Guest_Click(object sender, RoutedEventArgs e)
        {
            OpenMainWindow("Guest", 0, "Гость");
        }

        private void OpenMainWindow(string role, int userId, string userName)
        {
            var mainWindow = new MainWindow(role, userId, userName);
            mainWindow.Show();
            this.Close();
        }
    }
}