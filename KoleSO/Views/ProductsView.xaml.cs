using System;
using System.Collections.Generic;
using System.Windows.Controls;
using System.Data.SqlClient;
using System.Windows.Data;
using System.ComponentModel;
using System.Linq;
using KoleSO.Models;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace KoleSO.Views
{
    public partial class ProductsView : UserControl
    {
        private ICollectionView _view;
        private List<Product> _allProducts = new List<Product>();
        private string _role;
        private Product _selectedProduct;

        public ProductsView(string role = "Admin")
        {
            InitializeComponent();
            _role = role;

            if (_role != "Admin")
            {
                BtnAdd.Visibility = Visibility.Collapsed;
                BtnEdit.Visibility = Visibility.Collapsed;
                BtnDelete.Visibility = Visibility.Collapsed;
            }
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            LoadCategories();
            LoadProducts();
        }

        private void LoadCategories()
        {
            var list = new List<Category>();
            using (var conn = DB.GetConnection())
            {
                conn.Open();
                using (var cmd = new SqlCommand("SELECT CategoryID, Name FROM Categories ORDER BY Name", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new Category { CategoryID = reader.GetInt32(0), Name = reader.GetString(1) });
                    }
                }
            }
            list.Insert(0, new Category { CategoryID = 0, Name = "Все категории" });
            CategoryCombo.ItemsSource = list;
            CategoryCombo.SelectedIndex = 0;
        }

        private void LoadProducts()
        {
            _allProducts.Clear();

            string sql = @"
                SELECT p.ProductID, p.Name, p.CategoryID, c.Name AS CategoryName,
                       p.BrandID, b.Name AS BrandName, p.Price, p.StockQty, p.Description,
                       ISNULL(SUM(CASE WHEN o.OrderDate >= DATEADD(month, -1, GETDATE()) AND o.OrderDate < GETDATE() THEN oi.Quantity ELSE 0 END), 0) AS LastMonthSales
                FROM Products p
                LEFT JOIN Categories c ON c.CategoryID = p.CategoryID
                LEFT JOIN Brands     b ON b.BrandID     = p.BrandID
                LEFT JOIN OrderItems oi ON oi.ProductID = p.ProductID
                LEFT JOIN Orders o ON o.OrderID = oi.OrderID
                GROUP BY p.ProductID, p.Name, p.CategoryID, c.Name, p.BrandID, b.Name, p.Price, p.StockQty, p.Description
                ORDER BY p.Name";

            using (var conn = DB.GetConnection())
            {
                conn.Open();
                using (var cmd = new SqlCommand(sql, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int lastMonthSales = reader.GetInt32(9);
                        decimal originalPrice = reader.GetDecimal(6);

                        var product = new Product
                        {
                            ProductID = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            CategoryID = reader.IsDBNull(2) ? (int?)null : reader.GetInt32(2),
                            CategoryName = reader.IsDBNull(3) ? "" : reader.GetString(3),
                            BrandID = reader.IsDBNull(4) ? (int?)null : reader.GetInt32(4),
                            BrandName = reader.IsDBNull(5) ? "" : reader.GetString(5),
                            Price = originalPrice,
                            StockQty = reader.GetInt32(7),
                            Description = reader.IsDBNull(8) ? "" : reader.GetString(8)
                        };

                        if (lastMonthSales == 0)
                        {
                            product.HasDiscount = true;
                            product.DiscountPrice = Math.Round(originalPrice * 0.75m, 2);
                        }
                        else
                        {
                            product.HasDiscount = false;
                            product.DiscountPrice = originalPrice;
                        }

                        _allProducts.Add(product);
                    }
                }
            }

            _view = CollectionViewSource.GetDefaultView(_allProducts);
            _view.Filter = FilterProducts;
            ProductsList.ItemsSource = _view;
            StatusText.Text = $"Всего товаров: {_allProducts.Count}";
        }

        private bool FilterProducts(object item)
        {
            if (!(item is Product product)) return false;

            string searchText = SearchBox.Text.ToLower();
            if (!string.IsNullOrWhiteSpace(searchText))
            {
                if (!product.Name.ToLower().Contains(searchText) && !product.BrandName.ToLower().Contains(searchText))
                    return false;
            }

            if (CategoryCombo.SelectedValue is int catId && catId != 0)
            {
                if (product.CategoryID != catId) return false;
            }

            return true;
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => _view?.Refresh();
        private void CategoryCombo_SelectionChanged(object sender, SelectionChangedEventArgs e) => _view?.Refresh();

        private void SortCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_view == null) return;
            string sortType = ((ComboBoxItem)SortCombo.SelectedItem).Content.ToString();
            _view.SortDescriptions.Clear();

            if (sortType == "Цена (по возрастанию)") _view.SortDescriptions.Add(new SortDescription("Price", ListSortDirection.Ascending));
            else if (sortType == "Цена (по убыванию)") _view.SortDescriptions.Add(new SortDescription("Price", ListSortDirection.Descending));
            else _view.SortDescriptions.Add(new SortDescription("Name", ListSortDirection.Ascending));
        }

        private void ProductCard_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is Product product)
            {
                _selectedProduct = product;

                if (_role == "Admin")
                {
                    var editWindow = new ProductEditWindow(_selectedProduct);
                    editWindow.Owner = Window.GetWindow(this);
                    if (editWindow.ShowDialog() == true)
                    {
                        LoadProducts();
                    }
                }
            }
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            var editWindow = new ProductEditWindow();
            editWindow.Owner = Window.GetWindow(this);
            if (editWindow.ShowDialog() == true) LoadProducts();
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedProduct != null)
            {
                var editWindow = new ProductEditWindow(_selectedProduct);
                editWindow.Owner = Window.GetWindow(this);
                if (editWindow.ShowDialog() == true) LoadProducts();
            }
            else MessageBox.Show("Кликните по карточке товара, чтобы выбрать его.");
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedProduct != null)
            {
                var result = MessageBox.Show($"Удалить товар '{_selectedProduct.Name}'?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (result == MessageBoxResult.Yes)
                {
                    using (var conn = DB.GetConnection())
                    {
                        conn.Open();
                        using (var cmd = new SqlCommand("DELETE FROM Products WHERE ProductID = @id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", _selectedProduct.ProductID);
                            try { cmd.ExecuteNonQuery(); LoadProducts(); }
                            catch (SqlException) { MessageBox.Show("Нельзя удалить товар, так как он есть в заказах!"); }
                        }
                    }
                }
            }
            else MessageBox.Show("Кликните по карточке товара, чтобы выбрать его.");
        }

        private void MainScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            var scrollViewer = (ScrollViewer)sender;
            scrollViewer.ScrollToVerticalOffset(scrollViewer.VerticalOffset - e.Delta);
            e.Handled = true;
        }
    }
}