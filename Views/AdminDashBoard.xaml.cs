using Inventor_2.Model;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace Inventor_2.Views
{

    public partial class AdminDashBoard : Window
    {
        public AdminDashBoard()
        {
            InitializeComponent();
            LoadProduct();
        }

        private void LoadProduct()
        {
            try
            {
                using var db = new InventoryDB();
                var products = db.products
                    .Include(x => x.suppliers)
                    .Select(x => new
                    {
                        x.ProductID,
                        x.Name,
                        x.Description,
                        x.Price,
                        x.Quantity,
                        x.SupplierID
                    })
                    .OrderBy(x => x.ProductID)
                    .ToList();

                ProductGrid.ItemsSource = products;
            }
            catch (Exception ex)
            {
                ShowErrorMessage("Error loading products", ex);
            }
        }


        private void Add(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!ValidateInputs(out int productId, out int supplierId, out decimal price, out int quantity))
                    return;

                using var db = new InventoryDB();

                if (db.products.Any(p => p.ProductID == productId))
                {
                    ShowWarningMessage($"Product ID {productId} already exists!\nPlease use a different ID.");
                    txtProid.Focus();
                    txtProid.SelectAll();
                    return;
                }

                // التحقق من وجود المورد
                var supplierExists = db.suppliers.Any(s => s.SupplierID == supplierId);
                if (!supplierExists)
                {
                    var result = MessageBox.Show(
                        $"Supplier ID {supplierId} does not exist in the database.\n\n" +
                        $"Do you want to add the product anyway?",
                        "Supplier Not Found",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                    if (result != MessageBoxResult.Yes)
                        return;
                }

                var newProduct = new Products()
                {
                    ProductID = productId,
                    Name = NamePro.Text.Trim(),
                    Description = txtDesc.Text.Trim(),
                    SupplierID = supplierId,
                    Price = price,
                    Quantity = quantity,
                };

                db.products.Add(newProduct);
                db.SaveChanges();

                LoadProduct();
                ShowSuccessMessage($"✅ Product added successfully!\n\nProduct: {newProduct.Name}\nID: {productId}");
                ClearInputs();
            }
            catch (Exception ex)
            {
                ShowErrorMessage("Error adding product", ex);
            }
        }

        private void Edit(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!int.TryParse(txtProid.Text, out int productId))
                {
                    ShowWarningMessage("Please select a product to edit!");
                    return;
                }

                if (string.IsNullOrWhiteSpace(NamePro.Text))
                {
                    ShowWarningMessage("Please enter a valid product name!");
                    NamePro.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtDesc.Text))
                {
                    ShowWarningMessage("Please enter a valid description!");
                    txtDesc.Focus();
                    return;
                }

                if (!int.TryParse(supid.Text, out int supplierId) || supplierId <= 0)
                {
                    ShowWarningMessage("Please enter a valid Supplier ID!");
                    supid.Focus();
                    return;
                }

                if (!decimal.TryParse(Price.Text, out decimal price) || price <= 0)
                {
                    ShowWarningMessage("Please enter a valid price (positive number)!");
                    Price.Focus();
                    return;
                }

                if (!int.TryParse(txtquant.Text, out int quantity) || quantity < 0)
                {
                    ShowWarningMessage("Please enter a valid quantity (non-negative number)!");
                    txtquant.Focus();
                    return;
                }

                using var db = new InventoryDB();
                var product = db.products.FirstOrDefault(x => x.ProductID == productId);

                if (product == null)
                {
                    ShowWarningMessage($"Product with ID {productId} not found in database!");
                    return;
                }

                string oldName = product.Name;
                var oldPrice = product.Price;
                int oldQuantity = product.Quantity;

                product.Name = NamePro.Text.Trim();
                product.Description = txtDesc.Text.Trim();
                product.SupplierID = supplierId;
                product.Price = price;
                product.Quantity = quantity;

                db.SaveChanges();
                LoadProduct();

                StringBuilder changes = new StringBuilder("✏️ Product updated successfully!\n\n");
                if (oldName != product.Name)
                    changes.AppendLine($"Name: {oldName} → {product.Name}");
                if (oldPrice != product.Price)
                    changes.AppendLine($"Price: {oldPrice:C} → {product.Price:C}");
                if (oldQuantity != product.Quantity)
                    changes.AppendLine($"Quantity: {oldQuantity} → {product.Quantity}");

                ShowSuccessMessage(changes.ToString());
                ClearInputs();
            }
            catch (Exception ex)
            {
                ShowErrorMessage("Error updating product", ex);
            }
        }


        private void Delete(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!int.TryParse(txtProid.Text, out int productId))
                {
                    ShowWarningMessage("Please select a product to delete!");
                    return;
                }

                using var db = new InventoryDB();
                var product = db.products.FirstOrDefault(x => x.ProductID == productId);

                if (product == null)
                {
                    ShowWarningMessage($"Product with ID {productId} not found in database!");
                    return;
                }

                var result = MessageBox.Show(
                    $"Are you sure you want to delete this product?\n\n" +
                    $"Product ID: {product.ProductID}\n" +
                    $"Name: {product.Name}\n" +
                    $"Quantity: {product.Quantity}\n\n" +
                    $"This action cannot be undone!",
                    "Confirm Delete",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result != MessageBoxResult.Yes)
                    return;

                db.products.Remove(product);
                db.SaveChanges();

                LoadProduct();
                ShowSuccessMessage($"🗑️ Product deleted successfully!\n\nProduct: {product.Name}");
                ClearInputs();
            }
            catch (Exception ex)
            {
                ShowErrorMessage("Error deleting product", ex);
            }
        }


        private void TasksGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ProductGrid.SelectedItem == null)
                return;

            dynamic selectedItem = ProductGrid.SelectedItem;

            txtProid.Text = selectedItem.ProductID.ToString() ?? "";
            NamePro.Text = selectedItem.Name?.ToString() ?? "";
            txtDesc.Text = selectedItem.Description?.ToString() ?? "";
            supid.Text = selectedItem.SupplierID.ToString() ?? "";
            Price.Text = selectedItem.Price.ToString() ?? "";
            txtquant.Text = selectedItem.Quantity.ToString() ?? "";
        }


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

        private bool ValidateInputs(out int productId, out int supplierId, out decimal price, out int quantity)
        {
            productId = 0;
            supplierId = 0;
            price = 0;
            quantity = 0;

            if (!int.TryParse(txtProid.Text, out productId) || productId <= 0)
            {
                ShowWarningMessage("Please enter a valid Product ID (positive number)!");
                txtProid.Focus();
                txtProid.SelectAll();
                return false;
            }

            if (string.IsNullOrWhiteSpace(NamePro.Text))
            {
                ShowWarningMessage("Please enter a valid product name!");
                NamePro.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtDesc.Text))
            {
                ShowWarningMessage("Please enter a valid description!");
                txtDesc.Focus();
                return false;
            }

            if (!int.TryParse(supid.Text, out supplierId) || supplierId <= 0)
            {
                ShowWarningMessage("Please enter a valid Supplier ID (positive number)!");
                supid.Focus();
                supid.SelectAll();
                return false;
            }

            if (!decimal.TryParse(Price.Text, out price) || price <= 0)
            {
                ShowWarningMessage("Please enter a valid price (positive number)!");
                Price.Focus();
                Price.SelectAll();
                return false;
            }

            if (!int.TryParse(txtquant.Text, out quantity) || quantity < 0)
            {
                ShowWarningMessage("Please enter a valid quantity (non-negative number)!");
                txtquant.Focus();
                txtquant.SelectAll();
                return false;
            }

            return true;
        }


        private void ClearInputs()
        {
            txtProid.Clear();
            NamePro.Clear();
            txtDesc.Clear();
            supid.Clear();
            Price.Clear();
            txtquant.Clear();
            ProductGrid.SelectedItem = null;
            txtProid.Focus();
        }

        private void ShowSuccessMessage(string message)
        {
            MessageBox.Show(
                message,
                "Success",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }


        private void ShowWarningMessage(string message)
        {
            MessageBox.Show(
                message,
                "Warning",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }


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