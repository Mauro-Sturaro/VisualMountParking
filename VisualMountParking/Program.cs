using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace VisualMountParking
{
	internal static class Program
	{
		/// <summary>
		/// The main entry point for the application.
		/// </summary>
		[STAThread]
		static void Main()
		{
			// Ogni eccezione non gestita viene scritta nel log su file invece di finire solo
			// nel popup standard di .NET (che non lascia traccia una volta chiuso).
			Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
			Application.ThreadException += (s, e) => ReportException("UI thread", e.Exception, canContinue: true);
			AppDomain.CurrentDomain.UnhandledException += (s, e) => ReportException("background thread", e.ExceptionObject as Exception, canContinue: false);
			TaskScheduler.UnobservedTaskException += (s, e) =>
			{
				AppLog.Error("Unobserved task exception", e.Exception);
				e.SetObserved();
			};

			AppLog.DeleteOldFiles();
			AppLog.Info($"Application started, version {Application.ProductVersion}");

			Application.EnableVisualStyles();
			Application.SetCompatibleTextRenderingDefault(false);

			Application.Run(new MainForm());

			AppLog.Info("Application closed");
		}

		private static bool _showingError;
		private static string _lastErrorShown;
		private static DateTime _lastErrorShownAt;

		private static void ReportException(string source, Exception ex, bool canContinue)
		{
			AppLog.Error($"Unhandled exception ({source})", ex);

			// Un errore che si ripete (es. in un timer) non deve generare una raffica di popup:
			// lo stesso messaggio si mostra al massimo una volta al minuto, e mai due insieme.
			var message = ex?.Message ?? "Unknown error";
			if (_showingError || (message == _lastErrorShown && DateTime.Now - _lastErrorShownAt < TimeSpan.FromMinutes(1)))
				return;
			_showingError = true;
			_lastErrorShown = message;
			_lastErrorShownAt = DateTime.Now;
			try
			{
				var text = $"Unexpected error: {message}\r\n\r\nDetails were written to the log file:\r\n{AppLog.CurrentLogFile}";
				text += canContinue ? "\r\n\r\nThe application will continue." : "\r\n\r\nThe application must close.";
				MessageBox.Show(text, "Visual Mount Parking", MessageBoxButtons.OK, MessageBoxIcon.Error);
			}
			catch
			{
				// niente da fare: l'errore è comunque nel log
			}
			finally
			{
				_showingError = false;
			}
		}
	}
}
