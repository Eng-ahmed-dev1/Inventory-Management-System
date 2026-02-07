using Inventor_2.Model;
using Inventor_2.Views;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Inventor_2
{
    /// <summary>
    /// Interaction logic for Login.xaml
    /// </summary>
    public partial class Login : Window
    {
        public Login()
        {
            InitializeComponent();

            // Set focus to username field
            txtUsername.Focus();

            txtPassword.KeyDown += TxtPassword_KeyDown;
        }

    
        private void TxtPassword_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                Loginbtn(sender, e);
            }
        }

        private void Loginbtn(object sender, RoutedEventArgs e)
        {
            try
            {
                HideError();

                if (string.IsNullOrWhiteSpace(txtUsername.Text))
                {
                    ShowError("Please enter your username");
                    txtUsername.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtPassword.Password))
                {
                    ShowError("Please enter your password");
                    txtPassword.Focus();
                    return;
                }

                using var db = new InventoryDB();

                var user = db.users.FirstOrDefault(x => x.Name == txtUsername.Text.Trim());

                if (user == null)
                {
                    ShowError("User not found! Please check your username.");
                    txtUsername.SelectAll();
                    txtUsername.Focus();
                    return;
                }

                if (user.Password != txtPassword.Password)
                {
                    ShowError("Incorrect password! Please try again.");
                    txtPassword.Password = "";
                    txtPassword.Focus();
                    return;
                }

                NavigateBasedOnRole(user);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"An error occurred during login:\n\n{ex.InnerException?.Message ?? ex.Message}",
                    "Login Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void NavigateBasedOnRole(Users user)
        {
            try
            {
                Window dashboardWindow = null;

                switch (user.Role)
                {
                    case "Administrator":
                        dashboardWindow = new AdminDashBoard();
                        break;

                    case "Stock Clerk":
                        dashboardWindow = new StockClerk(user.UserID);
                        break;

                    default:
                        MessageBox.Show(
                            $"Access Denied!\n\nYour role '{user.Role}' does not have access to this system.",
                            "Access Denied",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                }

                if (dashboardWindow != null)
                {
                    MessageBox.Show(
                        $"Welcome, {user.Name}!\n\nRole: {user.Role}",
                        "Login Successful",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    dashboardWindow.Show();
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error opening dashboard:\n\n{ex.Message}",
                    "Navigation Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void ShowError(string message)
        {
            ErrorMessageLab.Text = message;
            ErrorBorder.Visibility = Visibility.Visible;
        }


        private void HideError()
        {
            ErrorBorder.Visibility = Visibility.Collapsed;
            ErrorMessageLab.Text = "";
        }
        private void CloseWindow(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Are you sure you want to exit?",
                "Exit Application",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                Application.Current.Shutdown();
            }
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);

            // DragMove disabled for now
            // Allow typing in textboxes without interference
        }
    }
}
