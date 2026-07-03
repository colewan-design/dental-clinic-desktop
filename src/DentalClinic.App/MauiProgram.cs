using DentalClinic.App.Services;
using Microsoft.Extensions.Logging;

namespace DentalClinic.App;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		AppDomain.CurrentDomain.UnhandledException += (_, e) =>
			File.AppendAllText(Path.Combine(Path.GetTempPath(), "dentalclinic_crash.log"),
				$"{DateTime.Now:O} UnhandledException: {e.ExceptionObject}\n\n");
		TaskScheduler.UnobservedTaskException += (_, e) =>
			File.AppendAllText(Path.Combine(Path.GetTempPath(), "dentalclinic_crash.log"),
				$"{DateTime.Now:O} UnobservedTaskException: {e.Exception}\n\n");

		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		builder.Services.AddSingleton<ApiClient>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
