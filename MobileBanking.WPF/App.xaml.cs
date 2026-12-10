using System.Windows;
using System.Windows.Threading;
using BankingCore.Interfaces;
using BankingCore.Services;
using Microsoft.Extensions.DependencyInjection;
using MobileBanking.WPF.ViewModels;

namespace MobileBanking.WPF;

public partial class App : System.Windows.Application
{
    private ServiceProvider? _serviceProvider;

    public App()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        var logger = _serviceProvider.GetRequiredService<ILogger>();
        logger.LogInfo("Запуск WPF-застосунку PolyBank (контейнер DI ініціалізовано).");

        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IDataStorage, JsonDataStorage>();
        services.AddSingleton<ILogger, FileLogger>();
        services.AddSingleton<BankService>();
        services.AddTransient<MainViewModel>();
        services.AddTransient<MainWindow>();
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        var logger = _serviceProvider?.GetService<ILogger>();
        logger?.LogCritical("Критичний необроблений виняток інтерфейсу користувача", e.Exception);
        System.Windows.MessageBox.Show(
            $"Виникла критична помилка: {e.Exception.Message}",
            "PolyBank — Помилка",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        var logger = _serviceProvider?.GetService<ILogger>();
        logger?.LogCritical("Критичний необроблений виняток домену застосунку", e.ExceptionObject as Exception);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }
}
