using System;
using System.Windows;
using projectSham.Models;
using projectSham.Services;

namespace projectSham;

public partial class LoginWindow : Window
{
    private readonly AuthService _authService;

    public LoginWindow()
    {
        InitializeComponent();
        _authService = new AuthService(App.DbContext);
    }

    private async void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        var username = UsernameTextBox.Text.Trim();
        var password = PasswordBox.Password;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            MessageBox.Show("Введите логин и пароль.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var user = await _authService.LoginAsync(username, password);
            if (user == null)
            {
                MessageBox.Show("Неверный логин или пароль.", "Отказано", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            OpenRoleWindow(user);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка входа: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void RegisterButton_Click(object sender, RoutedEventArgs e)
    {
        var registerWindow = new RegisterWindow();
        registerWindow.Owner = this;
        registerWindow.ShowDialog();
    }

    private void OpenRoleWindow(User user)
    {
        Window targetWindow = user.Role == UserRole.Admin
            ? new MainWindow(user)
            : new UserWindow(user);

        targetWindow.Show();
        Close();
    }
}

