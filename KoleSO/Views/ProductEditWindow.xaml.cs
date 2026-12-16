using System;
using System.Collections.Generic;
using System.Windows;
using System.Data.SqlClient;
using System.IO;
using Microsoft.Win32;
using KoleSO.Models;
using System.Windows.Media.Imaging;

namespace KoleSO
{
    public partial class ProductEditWindow : Window
    {
        private int? _productId;
        private string _selectedImagePath = null;

        public ProductEditWindow()
        {
            InitializeComponent();
            _productId = null;
            Title = "Добавление товара";
            LoadCombos();
        }

        public ProductEditWindow(Product product)
        {
            InitializeComponent();
            _productId = product.ProductID;
            Title = "Редактирование товара";
            LoadCombos();

            // Заполняем поля текущими значениями
            NameBox.Text = product.Name;
            CategoryCombo.SelectedValue = product.CategoryID;
            BrandCombo.SelectedValue = product.BrandID;
            PriceBox.Text = product.Price.ToString();
            StockBox.Text = product.StockQty.ToString();

            // ВОТ ЗДЕСЬ ЗАГРУЖАЕТСЯ ОПИСАНИЕ
            DescriptionBox.Text = product.Description;

            // Загружаем текущую картинку товара
            LoadProductImage(product.ProductID);
        }

        private void LoadCombos()
        {
            using (var conn = DB.GetConnection())
            {
                conn.Open();
                var cats = new List<Category>();
                using (var cmd = new SqlCommand("SELECT CategoryID, Name FROM Categories", conn))
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) cats.Add(new Category { CategoryID = r.GetInt32(0), Name = r.GetString(1) });
                CategoryCombo.ItemsSource = cats;

                var brands = new List<Brand>();
                using (var cmd = new SqlCommand("SELECT BrandID, Name FROM Brands", conn))
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) brands.Add(new Brand { BrandID = r.GetInt32(0), Name = r.GetString(1) });
                BrandCombo.ItemsSource = brands;
            }
        }

        private void LoadProductImage(int productId)
        {
            string imagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", $"{productId}.png");

            if (File.Exists(imagePath))
            {
                byte[] imageData = File.ReadAllBytes(imagePath);

                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.StreamSource = new MemoryStream(imageData);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();

                PreviewImage.Source = bitmap;
            }
            else
            {
                PreviewImage.Source = null;
            }
        }

        private void SelectImage_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "Image files (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg";
            if (openFileDialog.ShowDialog() == true)
            {
                _selectedImagePath = openFileDialog.FileName;

                byte[] newData = File.ReadAllBytes(_selectedImagePath);
                var newBitmap = new BitmapImage();
                newBitmap.BeginInit();
                newBitmap.StreamSource = new MemoryStream(newData);
                newBitmap.CacheOption = BitmapCacheOption.OnLoad;
                newBitmap.EndInit();
                PreviewImage.Source = newBitmap;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(NameBox.Text) ||
                    CategoryCombo.SelectedValue == null ||
                    BrandCombo.SelectedValue == null ||
                    !decimal.TryParse(PriceBox.Text, out decimal price) ||
                    !int.TryParse(StockBox.Text, out int stock))
                {
                    MessageBox.Show("Заполните все поля корректно (цена и остаток должны быть числами).", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                int newId = 0;

                using (var conn = DB.GetConnection())
                {
                    conn.Open();
                    string sql;

                    if (_productId == null)
                    {
                        sql = "INSERT INTO Products (Name, CategoryID, BrandID, Price, StockQty, Description) OUTPUT INSERTED.ProductID VALUES (@name, @cat, @brand, @price, @stock, @desc)";
                    }
                    else
                    {
                        sql = "UPDATE Products SET Name=@name, CategoryID=@cat, BrandID=@brand, Price=@price, StockQty=@stock, Description=@desc WHERE ProductID=@id";
                    }

                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@name", NameBox.Text);
                        cmd.Parameters.AddWithValue("@cat", CategoryCombo.SelectedValue);
                        cmd.Parameters.AddWithValue("@brand", BrandCombo.SelectedValue);
                        cmd.Parameters.AddWithValue("@price", price);
                        cmd.Parameters.AddWithValue("@stock", stock);

                        // ВОТ ЗДЕСЬ СОХРАНЯЕТСЯ ОПИСАНИЕ
                        cmd.Parameters.AddWithValue("@desc", string.IsNullOrWhiteSpace(DescriptionBox.Text) ? (object)DBNull.Value : DescriptionBox.Text);

                        if (_productId != null)
                        {
                            cmd.Parameters.AddWithValue("@id", _productId.Value);
                            cmd.ExecuteNonQuery();
                        }
                        else
                        {
                            newId = (int)cmd.ExecuteScalar();
                        }
                    }
                }

                if (_selectedImagePath != null)
                {
                    int imageId = _productId ?? newId;
                    string imagesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");

                    if (!Directory.Exists(imagesDir))
                        Directory.CreateDirectory(imagesDir);

                    string destPath = Path.Combine(imagesDir, $"{imageId}.png");

                    PreviewImage.Source = null;

                    if (File.Exists(destPath))
                    {
                        File.Delete(destPath);
                    }

                    File.Copy(_selectedImagePath, destPath, true);
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}