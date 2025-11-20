using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using projectSham.Data;
using projectSham.Models;

namespace projectSham;

public partial class UserWindow : Window
{
    private readonly AppDbContext _context;
    private readonly User _currentUser;
    private readonly ObservableCollection<Book> _books = [];

    public UserWindow(User currentUser)
    {
        InitializeComponent();
        _context = App.DbContext;
        _currentUser = currentUser;

        BooksDataGrid.ItemsSource = _books;
        CurrentUserTextBlock.Text = $"{_currentUser.Username} (пользователь)";
    }

    private async void UserWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await RefreshBooksAsync();
    }

    private async Task RefreshBooksAsync()
    {
        _books.Clear();
        var books = await _context.Books
            .Include(b => b.IssuedToUser)
            .OrderBy(b => b.Title)
            .ToListAsync();

        foreach (var book in books)
        {
            _books.Add(book);
        }
    }

    private async void IssueButton_Click(object sender, RoutedEventArgs e)
    {
        if (BooksDataGrid.SelectedItem is not Book selected)
        {
            MessageBox.Show("Выберите книгу, которую хотите взять.", "Подсказка", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (selected.Status == BookStatus.Issued)
        {
            MessageBox.Show("Книга уже выдана.", "Инфо", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        selected.Status = BookStatus.Issued;
        selected.IssuedToUserId = _currentUser.Id;

        await _context.SaveChangesAsync();
        await RefreshBooksAsync();
    }

    private async void ReturnButton_Click(object sender, RoutedEventArgs e)
    {
        if (BooksDataGrid.SelectedItem is not Book selected)
        {
            MessageBox.Show("Выберите книгу, которую хотите вернуть.", "Подсказка", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (selected.Status == BookStatus.Available)
        {
            MessageBox.Show("Книга уже находится в библиотеке.", "Инфо", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (selected.IssuedToUserId != _currentUser.Id)
        {
            MessageBox.Show("Вы можете вернуть только те книги, которые взяли сами.", "Отказано", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        selected.Status = BookStatus.Available;
        selected.IssuedToUserId = null;

        await _context.SaveChangesAsync();
        await RefreshBooksAsync();
    }

    private void BooksDataGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (BooksDataGrid.SelectedItem is Book selected)
        {
            DescriptionTextBlock.Text = selected.Description ?? "—";
            StatusTextBlock.Text = selected.Status.ToString();
            IssuedToTextBlock.Text = selected.IssuedToUser?.Username ?? "Никому";
        }
        else
        {
            DescriptionTextBlock.Text = string.Empty;
            StatusTextBlock.Text = string.Empty;
            IssuedToTextBlock.Text = string.Empty;
        }
    }

    private void LogoutButton_Click(object sender, RoutedEventArgs e)
    {
        var loginWindow = new LoginWindow();
        loginWindow.Show();
        Close();
    }
}

