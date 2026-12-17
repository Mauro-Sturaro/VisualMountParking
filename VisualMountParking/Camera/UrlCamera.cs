using System;
using System.Drawing;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using VisualMountParking.Properties;

namespace VisualMountParking.Camera
{
    internal class UrlCamera : ICamera
    {
        // REOLINK Camera WebAPI documentation https://drive.google.com/file/d/15AFMQSMlMdpjL2USPsvYd-J9xWecrEf9/view

        // Un solo HttpClient condiviso: l'immagine viene ricaricata periodicamente (polling),
        // un'istanza per chiamata esaurirebbe le porte TCP disponibili nel lungo periodo.
        // La telecamera Reolink in rete locale usa un certificato self-signed: il bypass della
        // validazione è scoped a questo HttpClient (unico usato per parlare con la camera),
        // non a livello di processo come con ServicePointManager.
        private static readonly HttpClient _httpClient = CreateHttpClient();

        private static HttpClient CreateHttpClient()
        {
            var client = new HttpClient(new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (message, cert, chain, sslPolicyErrors) => true
            });
            // Il default di HttpClient è 100 s: con una camera bloccata AutoPark restava fermo
            // per quasi due minuti su una singola acquisizione.
            client.Timeout = TimeSpan.FromSeconds(10);
            // Ogni snapshot deve essere nuovo, mai una copia in cache
            client.DefaultRequestHeaders.CacheControl = new CacheControlHeaderValue { NoCache = true };
            return client;
        }

        string _URL;
        private readonly LogOnChange _log = new LogOnChange("Camera URL");

        public void Initialize(string settings)
        {
           _URL = settings;
        }

        public async Task<Bitmap> LoadImageAsync()
        {
            try
            {
                using (var response = await _httpClient.GetAsync(_URL))
                {
                    if (!response.IsSuccessStatusCode)
                    {
                        _log.Failure($"HTTP {(int)response.StatusCode} {response.ReasonPhrase} da '{WebUtils.MaskSecrets(_URL)}'");
                        return Resources.error;
                    }
                    using (var stream = await response.Content.ReadAsStreamAsync())
                    using (var image = Image.FromStream(stream))
                    {
                        _log.Success();
                        if (image is Bitmap bmp)
                            return (Bitmap)bmp.Clone();
                        return new Bitmap(image);
                    }
                }
            }
            catch (Exception ex)
            {
                _log.Failure($"immagine non caricata da '{WebUtils.MaskSecrets(_URL)}': {ex.GetType().Name}: {ex.Message}");
                return Resources.error;
            }
        }

        public void Dispose()
        {
            System.GC.SuppressFinalize(this);
        }
    }

}
