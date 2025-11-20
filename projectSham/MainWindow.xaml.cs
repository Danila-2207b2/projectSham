using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using projectSham.Data;
using projectSham.Models;

namespace projectSham
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly AppDbContext _context;
        private readonly ObservableCollection<Book> _books = [];
        private readonly ObservableCollection<User> _users = [];
        private readonly User _currentUser;

        public MainWindow(User currentUser)
        {
            InitializeComponent();
            _context = App.DbContext;

            if (currentUser.Role != UserRole.Admin)
            {
                throw new InvalidOperationException("Доступ к этому окну разрешён только администраторам.");
            }

            _currentUser = currentUser;

            BooksDataGrid.ItemsSource = _books;
            BookStatusComboBox.ItemsSource = Enum.GetValues(typeof(BookStatus));
            UsersDataGrid.ItemsSource = _users;

            CurrentUserTextBlock.Text = $"{_currentUser.Username} ({_currentUser.Role})";
            UpdateAccessControls();
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await RefreshBooksAsync();
            await RefreshUsersAsync();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            _books.Clear();
            ClearBookForm();
            var loginWindow = new LoginWindow();
            loginWindow.Show();
            Close();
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

        private async Task RefreshUsersAsync()
        {
            _users.Clear();
            var users = await _context.Users
                .Where(u => u.Role == UserRole.User)
                .Include(u => u.BorrowedBooks)
                .OrderBy(u => u.Username)
                .ToListAsync();

            foreach (var user in users)
            {
                _users.Add(user);
            }
        }

        private async void AddBookButton_Click(object sender, RoutedEventArgs e)
        {
            if (!IsAdmin())
            {
                MessageBox.Show("Добавление доступно только администратору.", "Отказано", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var title = BookTitleTextBox.Text.Trim();
            var author = BookAuthorTextBox.Text.Trim();
            var description = BookDescriptionTextBox.Text.Trim();
            var status = (BookStatus)(BookStatusComboBox.SelectedItem ?? BookStatus.Available);

            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(author))
            {
                MessageBox.Show("Заполните название и автора.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var book = new Book
            {
                Title = title,
                Author = author,
                Description = description,
                Status = status
            };

            _context.Books.Add(book);
            await _context.SaveChangesAsync();
            await RefreshBooksAsync();
            ClearBookForm();
        }

        private async void UpdateBookButton_Click(object sender, RoutedEventArgs e)
        {
            if (!IsAdmin())
            {
                MessageBox.Show("Редактирование доступно только администратору.", "Отказано", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (BooksDataGrid.SelectedItem is not Book selected)
            {
                MessageBox.Show("Выберите книгу для редактирования.", "Подсказка", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            selected.Title = BookTitleTextBox.Text.Trim();
            selected.Author = BookAuthorTextBox.Text.Trim();
            selected.Description = BookDescriptionTextBox.Text.Trim();
            selected.Status = (BookStatus)(BookStatusComboBox.SelectedItem ?? BookStatus.Available);

            if (string.IsNullOrWhiteSpace(selected.Title) || string.IsNullOrWhiteSpace(selected.Author))
            {
                MessageBox.Show("Название и автор обязательны.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _context.Books.Update(selected);
            await _context.SaveChangesAsync();
            await RefreshBooksAsync();
        }

        private async void DeleteBookButton_Click(object sender, RoutedEventArgs e)
        {
            if (!IsAdmin())
            {
                MessageBox.Show("Удаление доступно только администратору.", "Отказано", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (BooksDataGrid.SelectedItem is not Book selected)
            {
                MessageBox.Show("Выберите книгу для удаления.", "Подсказка", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (MessageBox.Show($"Удалить «{selected.Title}»?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }

            _context.Books.Remove(selected);
            await _context.SaveChangesAsync();
            await RefreshBooksAsync();
            ClearBookForm();
        }

        private async void AssignBookButton_Click(object sender, RoutedEventArgs e)
        {
            if (UsersDataGrid.SelectedItem is not User selectedUser)
            {
                MessageBox.Show("Выберите пользователя для выдачи книги.", "Подсказка", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (BooksDataGrid.SelectedItem is not Book selectedBook)
            {
                MessageBox.Show("Выберите книгу, которую хотите выдать.", "Подсказка", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (selectedBook.Status == BookStatus.Issued && selectedBook.IssuedToUserId == selectedUser.Id)
            {
                MessageBox.Show("Этот пользователь уже держит выбранную книгу.", "Инфо", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (selectedBook.Status == BookStatus.Issued && selectedBook.IssuedToUserId != selectedUser.Id)
            {
                var answer = MessageBox.Show(
                    "Книга сейчас выдана другому пользователю. Перевести её выбранному пользователю?",
                    "Подтверждение",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (answer != MessageBoxResult.Yes)
                {
                    return;
                }
            }

            selectedBook.Status = BookStatus.Issued;
            selectedBook.IssuedToUserId = selectedUser.Id;

            await _context.SaveChangesAsync();
            await RefreshBooksAsync();
            await RefreshUsersAsync();
            ReselectUser(selectedUser.Id);
            ReselectBook(selectedBook.Id);
        }

        private async void TakeBookButton_Click(object sender, RoutedEventArgs e)
        {
            if (UsersDataGrid.SelectedItem is not User selectedUser)
            {
                MessageBox.Show("Выберите пользователя, у которого хотите забрать книгу.", "Подсказка", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var selectedBook = BorrowedBooksListBox.SelectedItem as Book ?? BooksDataGrid.SelectedItem as Book;

            if (selectedBook == null)
            {
                MessageBox.Show("Выберите книгу, которую нужно забрать.", "Подсказка", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (selectedBook.Status == BookStatus.Available)
            {
                MessageBox.Show("Книга уже находится в библиотеке.", "Инфо", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (selectedBook.IssuedToUserId != selectedUser.Id)
            {
                MessageBox.Show("Выбранная книга не принадлежит выбранному пользователю.", "Отказано", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            selectedBook.Status = BookStatus.Available;
            selectedBook.IssuedToUserId = null;

            await _context.SaveChangesAsync();
            await RefreshBooksAsync();
            await RefreshUsersAsync();
            ReselectUser(selectedUser.Id);
            ReselectBook(selectedBook.Id);
        }

        private void BooksDataGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (BooksDataGrid.SelectedItem is Book selected)
            {
                BookTitleTextBox.Text = selected.Title;
                BookAuthorTextBox.Text = selected.Author;
                BookDescriptionTextBox.Text = selected.Description ?? string.Empty;
                BookStatusComboBox.SelectedItem = selected.Status;
            }
        }

        private void UsersDataGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (UsersDataGrid.SelectedItem is User user)
            {
                var books = user.BorrowedBooks?
                    .OrderBy(b => b.Title)
                    .ToList();

                BorrowedBooksListBox.ItemsSource = books;
                BorrowedBooksListBox.SelectedIndex = books?.Count > 0 ? 0 : -1;
            }
            else
            {
                BorrowedBooksListBox.ItemsSource = null;
            }
        }

        private void BorrowedBooksListBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (BorrowedBooksListBox.SelectedItem is Book book)
            {
                var match = _books.FirstOrDefault(b => b.Id == book.Id);
                if (match != null)
                {
                    BooksDataGrid.SelectedItem = match;
                }
            }
        }

        private void ClearBookForm()
        {
            BookTitleTextBox.Clear();
            BookAuthorTextBox.Clear();
            BookDescriptionTextBox.Clear();
            BookStatusComboBox.SelectedIndex = 0;
            BooksDataGrid.SelectedItem = null;
        }

        private bool IsAdmin() => _currentUser.Role == UserRole.Admin;

        private void UpdateAccessControls()
        {
            var isAdmin = IsAdmin();

            AddBookButton.IsEnabled = isAdmin;
            UpdateBookButton.IsEnabled = isAdmin;
            DeleteBookButton.IsEnabled = isAdmin;

            BookTitleTextBox.IsReadOnly = !isAdmin;
            BookAuthorTextBox.IsReadOnly = !isAdmin;
            BookDescriptionTextBox.IsReadOnly = !isAdmin;
            BookStatusComboBox.IsEnabled = isAdmin;

            AssignBookButton.IsEnabled = isAdmin;
            TakeBookButton.IsEnabled = isAdmin;
        }

        private void ReselectUser(int userId)
        {
            var user = _users.FirstOrDefault(u => u.Id == userId);
            if (user != null)
            {
                UsersDataGrid.SelectedItem = user;
            }
        }

        private void ReselectBook(int bookId)
        {
            var book = _books.FirstOrDefault(b => b.Id == bookId);
            if (book != null)
            {
                BooksDataGrid.SelectedItem = book;
            }
        }
    }
}