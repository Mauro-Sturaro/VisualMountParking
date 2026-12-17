using VisualMountParking.Properties;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace VisualMountParking
{
	internal class WebUtils
	{
		// Un solo HttpClient condiviso per tutta la vita dell'applicazione: crearne uno nuovo
		// ad ogni chiamata esaurisce le porte TCP disponibili nel lungo periodo (l'app fa polling
		// periodico), vedi https://docs.microsoft.com/en-us/dotnet/fundamentals/networking/http/httpclient-guidelines
		// La telecamera Reolink in rete locale usa un certificato self-signed: il bypass della
		// validazione vale solo per questo HttpClient (usato per la camera e i dispositivi in
		// rete locale), non per tutto il processo come farebbe ServicePointManager.
		private static readonly HttpClient _httpClient = new HttpClient(new HttpClientHandler
		{
			ServerCertificateCustomValidationCallback = (message, cert, chain, sslPolicyErrors) => true
		})
		{
			Timeout = TimeSpan.FromSeconds(10)
		};

		/// <summary>
		/// Nasconde le credenziali di un URL (user:pwd@host, password=..., pwd=..., token=...)
		/// prima di scriverlo in un log.
		/// </summary>
		public static string MaskSecrets(string url)
		{
			if (string.IsNullOrEmpty(url))
				return url;
			var masked = Regex.Replace(url, @"(://[^/:@]+:)[^/@]*@", "$1***@");
			masked = Regex.Replace(masked, @"((?:password|pwd|passwd|token)=)[^&]*", "$1***", RegexOptions.IgnoreCase);
			return masked;
		}

		private Bitmap LoadFromFile(string source)
		{
			var image = Image.FromFile(source);
			if (image is Bitmap)
				return (Bitmap)image;
			return new Bitmap(image);
		}

		public async Task<HttpResponseMessage> RunCommandURIAsync(CommandUri command)
		{
			var content = new StringContent(command.Body,
												Encoding.UTF8,
												"application/json"); //CONTENT-TYPE header

			HttpResponseMessage response;

			if (command.CommandVerb == CommandVerb.Get)
				response = await _httpClient.GetAsync(command.Uri);
			else
				response = await _httpClient.PostAsync(command.Uri, content);


			return response;
		}
	}
}
