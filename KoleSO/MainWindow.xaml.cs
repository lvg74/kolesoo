using System.Windows;
using KoleSO.Views;

namespace KoleSO
{
    public partial class MainWindow : Window
    {
        private string _role = "";
        private int _userId;

        public MainWindow(string role, int userId, string userName = "")
        {
            InitializeComponent();
            _role = role;
            _userId = userId;

            UserInfoText.Text = _role == "Guest" ? "Гость" : userName;

            ConfigureMenuByRole();
        }

        private void ConfigureMenuByRole()
        {
            if (_role == "Guest")
            {
                Title = "Магазин велосипедов «Колесо» (Гость)";
                BtnOrders.Visibility = Visibility.Collapsed;
                BtnCustomers.Visibility = Visibility.Collapsed;
                BtnNewSale.Visibility = Visibility.Collapsed;
            }
            else if (_role == "Client")
            {
                Title = "Магазин «Колесо» (Личный кабинет)";
                BtnCustomers.Visibility = Visibility.Collapsed;
                BtnNewSale.Visibility = Visibility.Visible; 
                BtnNewSale.Content = "Оформить заказ";     
                BtnOrders.Content = "Мои заказы";
            }
            else if (_role == "Admin")
            {
                Title = "Магазин велосипедов «Колесо» (Панель управления)";
            }
        }

        private void BtnProducts_Click(object sender, RoutedEventArgs e)
        {
            // Передаем роль в каталог
            MainContent.Content = new ProductsView(_role);
        }

        private void BtnOrders_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new OrdersView(_role, _userId);
        }

        private void BtnCustomers_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new CustomersView();
        }

        private void BtnNewSale_Click(object sender, RoutedEventArgs e)
        {
            // Передаем роль и ID, чтобы клиент не мог выбрать другого человека
            var saleWindow = new NewSaleWindow(_role, _userId);
            saleWindow.Owner = this;
            if (saleWindow.ShowDialog() == true)
            {
                if (MainContent.Content is ProductsView)
                {
                    MainContent.Content = new ProductsView(_role);
                }
            }
        }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
        private void ChangeUser_Click(object sender, RoutedEventArgs e)
        {
            // Открываем окно логина
            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();

            // Закрываем текущее главное окно
            this.Close();
        }
    }
}