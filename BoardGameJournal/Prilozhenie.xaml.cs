using System.IO;
using System.Windows;
using BoardGameJournal.Dannye;
using BoardGameJournal.Servisy;
using BoardGameJournal.ModeliEkranov;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BoardGameJournal;

public partial class Prilozhenie : Application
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

            services.AddDbContextFactory<KontekstBazyDannyh>(options =>
                options.UseSqlite($"Data Source={databasePath}"));

            services.AddSingleton<IDialogiService, DialogiService>();
            services.AddSingleton<KategoriiService>();
            services.AddSingleton<IgryService>();
            services.AddSingleton<IgrokiService>();
            services.AddSingleton<VstrechiService>();
            services.AddSingleton<StatistikaService>();
            services.AddSingleton<GlavnayaViewModel>();

            _serviceProvider = services.BuildServiceProvider();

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
