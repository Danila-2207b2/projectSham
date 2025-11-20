using System.Windows;
using Microsoft.EntityFrameworkCore;
using projectSham.Data;
using projectSham.Services;

namespace projectSham
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public static AppDbContext DbContext { get; private set; } = null!;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            DbContext = new AppDbContext();
            DbContext.Database.EnsureCreated();

            var authService = new AuthService(DbContext);
            authService.EnsureAdminAsync().GetAwaiter().GetResult();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            DbContext?.Dispose();
            base.OnExit(e);
        }
    }

}
