using System;
using System.Windows;
using projectSham.Services;

namespace projectSham;

public partial class RegisterWindow : Window
{
    private readonly AuthService _authService;

    public RegisterWindow()
    {
        InitializeComponent();
        _authService = new AuthService(App.DbContext);
    }

    private async void RegisterButton_Click(object sender, RoutedEventArgs e)
    {
        var username = UsernameTextBox.Text.Trim();
        var password = PasswordBox.Password;

        try
        {
            var (success, error) = await _authService.RegisterAsync(username, password);
            if (!success)
            {
                MessageBox.Show(error ?? "Не удалось зарегистрироваться.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBox.Show("Учетная запись создана. Теперь войдите в систему.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка регистрации: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}

