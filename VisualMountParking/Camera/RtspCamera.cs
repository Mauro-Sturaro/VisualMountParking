using Emgu.CV;
using Emgu.CV.CvEnum;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using VisualMountParking.Properties;

namespace VisualMountParking.Camera
{
    // Settings = URL RTSP completo, es. rtsp://user:pwd@192.168.1.100:554/h264Preview_01_sub
    //
    // Un thread dedicato legge di continuo lo stream (Read in un ciclo) e tiene solo l'ultimo
    // fotogramma: così il buffer RTSP non si accumula e LoadImageAsync restituisce sempre
    // un'immagine recente. Non si usa ImageGrabbed/Start() di Emgu.CV: quel ciclo si ferma
    // per sempre alla prima Grab() fallita, mentre IsOpened resta true, e l'immagine
    // resterebbe bloccata sul placeholder (o, peggio, sull'ultimo fotogramma ricevuto).
    internal class RtspCamera : ICamera
    {
        // Un fotogramma più vecchio di così non viene mai restituito come immagine valida:
        // l'AutoPark non deve lavorare su una vista congelata.
        static readonly TimeSpan MaxFrameAge = TimeSpan.FromSeconds(5);
        const int OpenTimeoutMs = 15000;
        const int ReadTimeoutMs = 10000;
        const int ReconnectDelayMs = 5000;

        string _url;
        string _safeUrl;
        readonly object _lock = new object();
        readonly ManualResetEvent _stopEvent = new ManualResetEvent(false);
        Thread _thread;
        bool _stopped;
        Mat _frame;
        DateTime _frameTimeUtc;
        DateTime _startUtc;
        string _status = "Connessione RTSP in corso...";
        string _lastError;

        public void Initialize(string settings)
        {
            _url = NormalizeUrl(settings?.Trim() ?? "");
            _safeUrl = MaskPassword(_url);
        }

        // Usata da SettingsForm per far attendere la Preview finché non arriva un frame vero.
        public bool IsReady
        {
            get { lock (_lock) return HasFreshFrame(); }
        }

        private bool HasFreshFrame() => _frame != null && DateTime.UtcNow - _frameTimeUtc < MaxFrameAge;

        public Task<Bitmap> LoadImageAsync()
        {
            lock (_lock)
            {
                if (_stopped)
                    return Task.FromResult((Bitmap)Resources.error);

                if (_thread == null)
                {
                    _startUtc = DateTime.UtcNow;
                    _thread = new Thread(Run) { IsBackground = true, Name = "RtspCamera reader" };
                    _thread.Start();
                }

                if (HasFreshFrame())
                    return Task.FromResult(_frame.ToBitmap());

                var text = _frame == null
                    ? _status
                    : $"Stream fermo da {(DateTime.UtcNow - _frameTimeUtc).TotalSeconds:0} s\n{_status}";
                return Task.FromResult(GetPlaceholder(text, _lastError, _safeUrl, DateTime.UtcNow - _startUtc));
            }
        }

        private void Run()
        {
            // RTSP su TCP: su UDP le Reolink perdono pacchetti (immagini grigie/strisciate) e il
            // firewall di Windows può bloccare del tutto l'RTP in ingresso.
            Environment.SetEnvironmentVariable("OPENCV_FFMPEG_CAPTURE_OPTIONS", "rtsp_transport;tcp");

            while (!_stopEvent.WaitOne(0))
            {
                SetStatus($"Connessione RTSP in corso...", null);
                AppLog.Info($"RTSP: connessione a {_safeUrl}");
                var sw = Stopwatch.StartNew();
                VideoCapture capture = null;
                try
                {
                    capture = new VideoCapture(_url, VideoCapture.API.Ffmpeg,
                        new Tuple<CapProp, int>(CapProp.OpenTimeoutMsec, OpenTimeoutMs),
                        new Tuple<CapProp, int>(CapProp.ReadTimeoutMsec, ReadTimeoutMs));

                    if (!capture.IsOpened)
                    {
                        var msg = $"Impossibile aprire lo stream (dopo {sw.Elapsed.TotalSeconds:0.0} s): " +
                                  "controlla indirizzo, porta, percorso (es. h264Preview_01_main), utente/password " +
                                  "e che RTSP sia attivo sulla camera.";
                        AppLog.Warning("RTSP: " + msg);
                        SetStatus("Nuovo tentativo tra pochi secondi...", msg);
                        _stopEvent.WaitOne(ReconnectDelayMs);
                        continue;
                    }

                    AppLog.Info($"RTSP: stream aperto in {sw.Elapsed.TotalSeconds:0.0} s");
                    SetStatus("Stream aperto, in attesa del primo fotogramma...", null);
                    ReadLoop(capture, sw);
                }
                catch (Exception ex)
                {
                    AppLog.Error($"RTSP: errore sullo stream {_safeUrl}", ex);
                    SetStatus("Nuovo tentativo tra pochi secondi...", ex.Message);
                    _stopEvent.WaitOne(ReconnectDelayMs);
                }
                finally
                {
                    // La VideoCapture la usa e la libera solo questo thread: nessuna corsa con Dispose().
                    capture?.Dispose();
                }
            }
        }

        private void ReadLoop(VideoCapture capture, Stopwatch sinceConnect)
        {
            using (var mat = new Mat())
            {
                bool first = true;
                int failures = 0;
                while (!_stopEvent.WaitOne(0))
                {
                    if (!capture.Read(mat) || mat.IsEmpty)
                    {
                        // Qualche lettura a vuoto è normale (pacchetti persi, attesa di un keyframe).
                        if (++failures > 50)
                        {
                            const string msg = "Stream interrotto (troppe letture fallite), riconnessione...";
                            AppLog.Warning("RTSP: " + msg);
                            SetStatus(msg, msg);
                            return;
                        }
                        Thread.Sleep(100);
                        continue;
                    }
                    failures = 0;

                    lock (_lock)
                    {
                        if (_stopped)
                            return;
                        if (_frame == null)
                            _frame = new Mat();
                        mat.CopyTo(_frame);
                        _frameTimeUtc = DateTime.UtcNow;
                        _lastError = null;
                    }

                    if (first)
                    {
                        first = false;
                        AppLog.Info($"RTSP: primo fotogramma {mat.Width}x{mat.Height} dopo {sinceConnect.Elapsed.TotalSeconds:0.0} s");
                        SetStatus("Stream attivo", null);
                    }
                }
            }
        }

        private void SetStatus(string status, string error)
        {
            lock (_lock)
            {
                _status = status;
                if (error != null)
                    _lastError = error;
            }
        }

        // Una password con caratteri come @ : / # rompe l'URL: la si codifica qui, così
        // in Settings si può scrivere la password così com'è. Una password già codificata
        // (%40 ecc.) resta invariata.
        internal static string NormalizeUrl(string url)
        {
            const string scheme = "rtsp://";
            if (!url.StartsWith(scheme, StringComparison.OrdinalIgnoreCase))
                return url;

            var rest = url.Substring(scheme.Length);
            int at = rest.LastIndexOf('@');
            if (at <= 0)
                return url;

            var userInfo = rest.Substring(0, at);
            var hostAndPath = rest.Substring(at + 1);
            int colon = userInfo.IndexOf(':');
            var user = colon < 0 ? userInfo : userInfo.Substring(0, colon);
            var pwd = colon < 0 ? null : userInfo.Substring(colon + 1);

            var encoded = Encode(user) + (pwd == null ? "" : ":" + Encode(pwd));
            return url.Substring(0, scheme.Length) + encoded + "@" + hostAndPath;
        }

        private static string Encode(string s) => Uri.EscapeDataString(Uri.UnescapeDataString(s));

        internal static string MaskPassword(string url)
        {
            int schemeEnd = url.IndexOf("://", StringComparison.Ordinal);
            int at = url.LastIndexOf('@');
            if (schemeEnd < 0 || at < schemeEnd)
                return url;
            int colon = url.IndexOf(':', schemeEnd + 3);
            if (colon < 0 || colon > at)
                return url;
            return url.Substring(0, colon + 1) + "***" + url.Substring(at);
        }

        private static Bitmap GetPlaceholder(string status, string lastError, string safeUrl, TimeSpan elapsed)
        {
            var text = $"{status}\n({elapsed.TotalSeconds:0} s)\n\n{safeUrl}";
            if (!string.IsNullOrEmpty(lastError))
                text += "\n\nUltimo errore:\n" + lastError;

            var bmp = new Bitmap(640, 480);
            using (var g = Graphics.FromImage(bmp))
            using (var font = new Font("Segoe UI", 12, FontStyle.Bold))
            using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.Clear(Color.FromArgb(45, 45, 48));
                var rect = new RectangleF(20, 20, bmp.Width - 40, bmp.Height - 40);
                g.DrawString(text, font, Brushes.Gainsboro, rect, format);
            }
            return bmp;
        }

        public void Dispose()
        {
            Thread thread;
            lock (_lock)
            {
                if (_stopped)
                    return;
                _stopped = true;
                thread = _thread;
                _frame?.Dispose();
                _frame = null;
            }
            _stopEvent.Set();
            // Una Read() bloccata sulla rete può durare fino a ReadTimeoutMs: non si aspetta
            // qui (Dispose può arrivare dal thread UI); il thread esce da solo e libera la
            // VideoCapture nel suo finally.
            thread?.Join(500);
            GC.SuppressFinalize(this);
        }
    }
}
