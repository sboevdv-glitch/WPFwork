using System.IO;
using System.Windows;
using BoardGameJournal.Data;
using BoardGameJournal.Services;
using BoardGameJournal.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BoardGameJournal;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            var dataDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BoardGameJournal");
            Directory.CreateDirectory(dataDirectory);
            var databasePath = Path.Combine(dataDirectory, "games.db");

            var services = new ServiceCollection();

            services.AddDbContextFactory<AppDbContext>(options =>
                options.UseSqlite($"Data Source={databasePath}"));

            services.AddSingleton<IDialogService, DialogService>();
            services.AddSingleton<CategoryService>();
            services.AddSingleton<GameService>();
            services.AddSingleton<PlayerService>();
            services.AddSingleton<SessionService>();
            services.AddSingleton<StatisticsService>();
            services.AddSingleton<MainViewModel>();

            _serviceProvider = services.BuildServiceProvider();

            var factory = _serviceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>();
            await using (var db = await factory.CreateDbContextAsync())
            {
                await db.Database.MigrateAsync();
                await DatabaseSeeder.SeedAsync(db);
            }

            var mainViewModel = _serviceProvider.GetRequiredService<MainViewModel>();
            var window = new MainWindow
            {
                DataContext = mainViewModel
            };

            MainWindow = window;
            window.Show();

            await mainViewModel.InitializeAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось запустить приложение.\n\n{ex.Message}",
                "IgroTeka",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }
}
