using Inventor_2.Model;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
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

namespace Inventor_2.Views
{
    /// <summary>
    /// Interaction logic for StockClerk.xaml
    /// </summary>
    public partial class StockClerk : Window
    {
        private int _CurrentStockClerk;

        public StockClerk(int currentStockClerk)
        {
            InitializeComponent();
            _CurrentStockClerk = currentStockClerk;
            LoadProductStock();
            LoadProductLowStock();
            NameLab();
        }

        /// <summary>
        /// تحميل المنتجات المتوفرة في المخزون (الكمية > 10)
        /// </summary>
        private void LoadProductStock()
        {
            try
            {
                using var db = new InventoryDB();
                var products = db.products
                    .Include(x => x.suppliers)
                    .Where(x => x.Quantity > 10)
                    .Select(x => new
                    {
                        x.ProductID,
                        x.Name,
                        x.Price,
                        x.Quantity,
                        x.SupplierID
                    })
                    .OrderBy(x => x.ProductID)
                    .ToList();

                Stock.ItemsSource = products;
            }
            catch (Exception ex)
            {
                ShowErrorMessage("Error loading available stock", ex);
            }
        }

        /// <summary>
        /// تحميل المنتجات منخفضة المخزون (الكمية <= 10)
        /// </summary>
        private void LoadProductLowStock()
        {
            try
            {
                using var db = new InventoryDB();
                var products = db.products
                    .Include(x => x.suppliers)
                    .Where(x => x.Quantity <= 10)
                    .Select(x => new
                    {
                        x.ProductID,
                        x.Name,
                        x.Price,
                        x.Quantity,
                        x.SupplierID
                    })
                    .OrderBy(x => x.Quantity)
                    .ThenBy(x => x.ProductID)
                    .ToList();

                LowStock.ItemsSource = products;
            }
            catch (Exception ex)
            {
                ShowErrorMessage("Error loading low stock items", ex);
            }
        }

        /// <summary>
        /// عرض اسم الموظف الحالي
        /// </summary>
        private void NameLab()
        {
            try
            {
                using var db = new InventoryDB();
                var user = db.users.FirstOrDefault(x => x.UserID == _CurrentStockClerk);

                if (user == null)
                {
                    ShowWarningMessage("User not found in the system!");
                    labName.Text = "Unknown User";
                    return;
                }

                labName.Text = user.Name;
            }
            catch (Exception ex)
            {
                ShowErrorMessage("Error loading user information", ex);
                labName.Text = "Error";
            }
        }

        /// <summary>
        /// شحن المنتجات (تقليل الكمية من المخزون)
        /// </summary>
        private void btn_Shipping(object sender, RoutedEventArgs e)
        {
            try
            {
                // التحقق من إدخال معرف المنتج
                if (!int.TryParse(txtproid.Text, out int productId) || productId <= 0)
                {
                    ShowWarningMessage("Please enter a valid Product ID (positive number)!");
                    txtproid.Focus();
                    txtproid.SelectAll();
                    return;
                }

                // التحقق من إدخال الكمية
                if (!int.TryParse(txtquant.Text, out int quantityToShip) || quantityToShip <= 0)
                {
                    ShowWarningMessage("Please enter a valid quantity to ship (positive number)!");
                    txtquant.Focus();
                    txtquant.SelectAll();
                    return;
                }

                using var db = new InventoryDB();

                // البحث عن المنتج
                var product = db.products.FirstOrDefault(x => x.ProductID == productId);

                if (product == null)
                {
                    ShowWarningMessage($"Product with ID {productId} not found in the database!");
                    txtproid.SelectAll();
                    return;
                }

                // التحقق من توفر الكمية المطلوبة
                if (product.Quantity < quantityToShip)
                {
                    ShowWarningMessage(
                        $"Insufficient stock!\n\n" +
                        $"Available: {product.Quantity} units\n" +
                        $"Requested: {quantityToShip} units\n" +
                        $"Shortage: {quantityToShip - product.Quantity} units");
                    return;
                }

                // تأكيد عملية الشحن
                var result = MessageBox.Show(
                    $"Confirm Shipping Details:\n\n" +
                    $"Product: {product.Name}\n" +
                    $"Product ID: {productId}\n" +
                    $"Quantity to Ship: {quantityToShip} units\n" +
                    $"Remaining Stock: {product.Quantity - quantityToShip} units\n\n" +
                    $"Do you want to proceed with shipping?",
                    "Confirm Shipping",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes)
                    return;

                // تنفيذ عملية الشحن
                product.Quantity -= quantityToShip;
                db.SaveChanges();

                // تحديث الجداول
                LoadProductStock();
                LoadProductLowStock();

                // عرض رسالة النجاح
                ShowSuccessMessage(
                    $"✅ Product shipped successfully!\n\n" +
                    $"Product: {product.Name}\n" +
                    $"Shipped Quantity: {quantityToShip} units\n" +
                    $"Remaining Stock: {product.Quantity} units");

                // مسح الحقول
                ClearShippingForm();
            }
            catch (Exception ex)
            {
                ShowErrorMessage("Error processing shipment", ex);
            }
        }

        /// <summary>
        /// تسجيل الخروج
        /// </summary>
        private void Logout(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Are you sure you want to logout?",
                "Confirm Logout",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                new Login().Show();
                this.Close();
            }
        }

        #region Helper Methods

        /// <summary>
        /// مسح حقول الشحن
        /// </summary>
        private void ClearShippingForm()
        {
            txtproid.Text = "";
            txtquant.Text = "";
            txtproid.Focus();
        }

        /// <summary>
        /// عرض رسالة نجاح
        /// </summary>
        private void ShowSuccessMessage(string message)
        {
            MessageBox.Show(
                message,
                "Success",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        /// <summary>
        /// عرض رسالة تحذير
        /// </summary>
        private void ShowWarningMessage(string message)
        {
            MessageBox.Show(
                message,
                "Warning",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        /// <summary>
        /// عرض رسالة خطأ
        /// </summary>
        private void ShowErrorMessage(string context, Exception ex)
        {
            string errorMessage = $"{context}:\n\n{ex.InnerException?.Message ?? ex.Message}";
            MessageBox.Show(
                errorMessage,
                "Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }

        #endregion
    }
}
