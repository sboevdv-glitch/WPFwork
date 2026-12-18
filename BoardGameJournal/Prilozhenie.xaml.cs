using System.IO;
using System.Windows;
using BoardGameJournal.Dannye;
using BoardGameJournal.Servisy;
using BoardGameJournal.ModeliEkranov;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BoardGameJournal;

/// <summary>
/// Точка входа приложения: настраивает DI, базу данных SQLite и открывает главное окно.
/// </summary>
public partial class Prilozhenie : Application
{
    private ServiceProvider? _serviceProvider;

    /// <summary>
    /// Создаёт папку данных, применяет миграции, добавляет демо-данные при первом запуске
    /// и показывает главное окно. Ошибки запуска выводятся пользователю сообщением.
    /// </summary>
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            // База лежит в профиле пользователя, поэтому не зависит от папки запуска exe.
            var dataDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BoardGameJournal");
            Directory.CreateDirectory(dataDirectory);
            var databasePath = Path.Combine(dataDirectory, "games.db");

            // Фабрика контекста безопасна для параллельных запросов из ViewModel.
            var services = new ServiceCollection();

            services.AddDbContextFactory<KontekstBazyDannyh>(options =>
                options.UseSqlite($"Data Source={databasePath}"));

            // Сервисы не хранят состояние, поэтому живут всё время работы приложения.
            services.AddSingleton<IDialogiService, DialogiService>();
            services.AddSingleton<KategoriiService>();
            services.AddSingleton<IgryService>();
            services.AddSingleton<IgrokiService>();
            services.AddSingleton<VstrechiService>();
            services.AddSingleton<StatistikaService>();
            services.AddSingleton<GlavnayaViewModel>();

            _serviceProvider = services.BuildServiceProvider();

            // Схему обновляем миграциями, а не EnsureCreated, чтобы старые базы не теряли данные.
            var factory = _serviceProvider.GetRequiredService<IDbContextFactory<KontekstBazyDannyh>>();
            await using (var db = await factory.CreateDbContextAsync())
            {
                await db.Database.MigrateAsync();
                await ZapolnenieBazy.SeedAsync(db);
            }

            var mainViewModel = _serviceProvider.GetRequiredService<GlavnayaViewModel>();
            var window = new GlavnoeOkno
            {
                DataContext = mainViewModel
            };

            MainWindow = window;
            window.Show();

            // Каталог загружается после показа окна, чтобы UI успел отрисоваться.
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

    // Освобождаем контейнер DI: вместе с ним закрываются соединения и ресурсы.
    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }
}
