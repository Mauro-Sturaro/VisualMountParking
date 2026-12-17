using ASCOM.DeviceInterface;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Drawing;
using System.Diagnostics;
using VisualMountParking.Camera;
using VisualMountParking.Markers;
using System.Linq;

namespace VisualMountParking
{
    internal class AutoPark
    {
        private MyTelescope _MyTelescope;
        private MarkerMatchEngine _MarkerMatch = new MarkerMatchEngine(null);
        private Config _Config;
        private ICamera _Camera;

        public Bitmap CurrentImage { get; private set; }
        public void Initialize(Config config, MarkerMatchEngine markerMatch, MyTelescope myTelescope)
        {
            _Config = config;
            _MarkerMatch = markerMatch;
            _MyTelescope = myTelescope;
            ConnectCamera(config);
        }

        public void ChangeVerifier(MarkerMatchEngine marlerMatch)
        {
            _MarkerMatch = marlerMatch;
        }

        private void ConnectCamera(Config config)
        {
            _Camera?.Dispose();
            try
            {
                _Camera = CameraFactory.Instance.GetCamera(config.CameraName);
                _Camera.Initialize(config.CameraSettings);
            }
            catch (Exception ex)
            {
                AppLog.Error($"Camera '{config.CameraName}' non inizializzata, nessuna immagine disponibile", ex);
                _Camera = CameraFactory.Instance.GetCamera("None");
            }
        }

        public Action<string> Logger { get; set; }

        private void LogWriteLine(string message)
        {
            AppLog.Info("AutoPark: " + message);
            var logger = Logger;
            if (logger == null)
                return;
            logger($"[{DateTime.Now:HH:mm:ss}] {message}\r\n");
        }

        /// <summary>
        /// Get Marker position relative to target
        /// </summary>
        // Con poca luce o fuoco imperfetto il riconoscimento ArUco può fallire su singoli
        // fotogrammi. Le misure si fanno a montatura ferma, quindi riprovare è sicuro.
        private int MeasureAttempts => Math.Max(1, _Config.MarkerRecognitionAttempts);
        private const int MeasureRetryDelayMs = 300;

        private async Task<(double, double)> GetMarkerRelativePositionAsync(int markerId, CancellationToken cancellationToken)
        {
            ZoneMatch zone = null;
            for (int attempt = 1; ; attempt++)
            {
                await UpdateImageAndPosition();
                zone = _MarkerMatch.MatchList.Find((z) => z.ZoneId == markerId);
                if (zone != null && zone.Target != null)
                    break;
                if (attempt >= MeasureAttempts)
                    throw new AutoParkException($"Marker {markerId} not found ({MeasureAttempts} attempts).");
                LogWriteLine($"Marker {markerId} not recognized, retry {attempt}/{MeasureAttempts - 1}");
                await Task.Delay(MeasureRetryDelayMs, cancellationToken);
            }

            var x = zone.Target.X - zone.Source.X;
            var y = zone.Target.Y - zone.Source.Y;
            (double, double) res = (x, y);
            return res;
            //var distance = Math.Sqrt(Math.Pow(zone.Target.X - zone.Source.X, 2) + Math.Pow(zone.Target.Y - zone.Source.Y, 2));
            //return distance;
        }

        // Una sola acquisizione+analisi alla volta: timer dell'immagine, movimenti manuali e
        // AutoPark chiamano tutti UpdateImageAndPosition; senza serializzazione una chiamata
        // poteva fare Dispose() di CurrentImage mentre un'altra la stava ancora analizzando.
        private readonly SemaphoreSlim _acquireLock = new SemaphoreSlim(1, 1);

        public async Task UpdateImageAndPosition()
        {
            await _acquireLock.WaitAsync();
            try
            {
                await LoadNewImage();
                await CheckPosition(CurrentImage);
            }
            finally
            {
                _acquireLock.Release();
            }
        }

        private EventHandler<ImageChangedEventArgs> _ImageChanged;
        public event EventHandler<ImageChangedEventArgs> ImageChanged { add { _ImageChanged += value; } remove { _ImageChanged -= value; } }

        public async Task<bool> LoadNewImage()
        {
            var image = await _Camera.LoadImageAsync();

            var previousImage = CurrentImage;
            var eh = _ImageChanged;
            if (eh != null)
                eh(this, new ImageChangedEventArgs { NewImage = image });
            previousImage?.Dispose();
            CurrentImage = image;

            ////-- per debug
            //CurrentImage = _PatternVerifier.GetDetectionImage();
            ////

            return true;
        }

        /// <summary>
        /// Position of RA/DEC Markers is in tolerance range?
        /// null if Markers are not detected.
        /// </summary>
        public bool? InRange { get; set; }

        /// <summary>
        /// Raised after every position check, when <see cref="InRange"/> has been updated.
        /// </summary>
        public event EventHandler PositionChecked;

        public async Task CheckPosition(Bitmap image)
        {
            await Task.Run(() =>
            {
                _MarkerMatch.SearchMatch(image);
                var ar = _MarkerMatch.MatchList.FirstOrDefault((m) => m.ZoneId == _Config.AutoParkAR.MarkerId);
                var dec = _MarkerMatch.MatchList.FirstOrDefault((m) => m.ZoneId == _Config.AutoParkDec.MarkerId);
                if (ar == null || dec == null)
                {
                    InRange = null;
                }
                else
                {
                    var maxdelta = _Config.PositionTolerance;
                    InRange = ar.GetDistance() <= maxdelta && dec.GetDistance() <= maxdelta;
                }
            });
            PositionChecked?.Invoke(this, EventArgs.Empty);
        }

        internal IList<MarkerPoint> GetReferenceZone()
        {
            return _MarkerMatch.ReferenceMarkers;
        }

        internal IList<ZoneMatch> GetZoneMatch(bool all = true)
        {
            // Copia: la lista dell'engine non va modificata (prima qui si aggiungevano voci
            // fittizie con Target == null alla lista usata anche da AutoPark).
            var matchList = new List<ZoneMatch>(_MarkerMatch.MatchList);
            if (all)
                foreach (var zone in GetReferenceZone())
                {
                    if (!matchList.Exists((m) => m.ZoneId == zone.Id))
                    {
                        var z = new ZoneMatch { ZoneId = zone.Id, Source = zone };
                        matchList.Add(z);
                    }
                }
            return matchList;
        }

        // Limiti di sicurezza del ciclo di correzione
        private const int MaxIterationsPerAxis = 15;
        private const double MinMoveSeconds = 0.2;
        // Sotto questa distanza (px) il marker è considerato sul riferimento
        private const double OnTargetPixels = 0.5;
        // Spostamento minimo (px) per considerare affidabile una misura
        private const double MinMeasurablePixels = 1;

        // Tempo di movimento ancora disponibile nella procedura in corso
        private double _remainingMoveSeconds;

        /// <summary>
        /// Porta i marker sulla posizione di riferimento, un asse alla volta.
        /// Ritorna true solo se alla fine entrambi i marker sono in tolleranza.
        /// Lancia AutoParkException se la procedura viene interrotta da un controllo di sicurezza.
        /// </summary>
        public async Task<bool> SlaveToReference(CancellationToken cancellationToken)
        {
            var apRA = _Config.AutoParkAR;
            var apDec = _Config.AutoParkDec;

            var raTime = _Config.AutoParkRaSeconds;
            var decTime = _Config.AutoParkDecSeconds;
            var speed = _Config.AutoParkSpeed;
            var rate = _Config.GetRate(speed);

            // Il tempo per pixel misurato vale solo per la velocità con cui è stato misurato
            var speedKey = $"{speed}|{rate}|{_Config.GetSpeedCommand(speed)}|{_Config.SpeedCommandRaw}";
            if (speedKey != _savedTravelTimeSpeedKey)
            {
                savedTravelTime.Clear();
                _savedTravelTimeSpeedKey = speedKey;
            }

            _remainingMoveSeconds = _Config.MaxAutoParkMoveSeconds > 0
                ? _Config.MaxAutoParkMoveSeconds
                : 5 * (raTime + decTime);
            LogWriteLine($"AutoPark started, speed {speed} ({rate:0.####}°/s), total move time budget {_remainingMoveSeconds:0.0}s");

            // Con il tracking attivo l'asse RA continuerebbe a muoversi durante le misure
            _MyTelescope.SetTrackingOff();

            // Il secondo giro recupera i casi in cui il primo si è fermato fuori tolleranza
            // (es. mossa residua sotto il minimo); se un asse è già sul riferimento esce subito.
            for (int pass = 1; pass <= 2; pass++)
            {
                LogWriteLine($"-- Pass {pass}: RA axis --");
                await SlewOneAxis(TelescopeAxes.axisPrimary, rate, raTime, apRA.ReverseDirection, apRA.MarkerId, cancellationToken);
                LogWriteLine($"-- Pass {pass}: DEC axis --");
                await SlewOneAxis(TelescopeAxes.axisSecondary, rate, decTime, apDec.ReverseDirection, apDec.MarkerId, cancellationToken);

                await CheckInRangeAsync(cancellationToken);
                if (InRange == true)
                    break;
            }

            var success = InRange == true;
            LogWriteLine(success ? "AutoPark completed: markers in tolerance"
                : InRange == false ? "AutoPark completed: markers NOT in tolerance"
                : "AutoPark completed: markers NOT recognized, position unknown");
            return success;
        }

        // Verifica finale: ripete l'acquisizione finché i marker vengono riconosciuti, per
        // non scambiare un fotogramma illeggibile per "fuori tolleranza".
        private async Task CheckInRangeAsync(CancellationToken cancellationToken)
        {
            for (int attempt = 1; ; attempt++)
            {
                await UpdateImageAndPosition();
                if (InRange.HasValue || attempt >= MeasureAttempts)
                    return;
                LogWriteLine($"Markers not recognized in final check, retry {attempt}/{MeasureAttempts - 1}");
                await Task.Delay(MeasureRetryDelayMs, cancellationToken);
            }
        }

        private static double Length((double x, double y) v) => Math.Sqrt(v.x * v.x + v.y * v.y);

        private async Task SlewOneAxis(TelescopeAxes axis, double rate, double time, bool reverseDirection, int markerId, CancellationToken cancellationToken)
        {
            if (markerId <= 0)
                return;

            var A = await GetMarkerRelativePositionAsync(markerId, cancellationToken);
            var initialDistance = Length(A);
            if (initialDistance < MinMeasurablePixels)
            {
                LogWriteLine($"{axis}: already on target ({initialDistance:0.0} px)");
                return;
            }

            // Verso della prima mossa: euristica sul segno di x (+ ReverseDirection).
            // Dalla seconda mossa in poi il verso viene dalla misura dello spostamento reale.
            var reverse = A.Item1 < 0;
            if (reverseDirection)
                reverse = !reverse;
            if (reverse)
                rate = -rate;

            // Se il tempo per pixel è già stato misurato, la prima mossa copre tutta la distanza
            bool knownTpp = savedTravelTime.TryGetValue(axis, out double tpp);
            if (knownTpp)
                time = tpp * initialDistance;

            var bestDistance = initialDistance;
            var settleMs = (int)(_Config.SettleSeconds * 1000);

            for (int iteration = 1; ; iteration++)
            {
                if (iteration > MaxIterationsPerAxis)
                    throw new AutoParkException($"{axis}: not converged after {MaxIterationsPerAxis} moves (distance {Length(A):0.0} px)");

                if (time < MinMoveSeconds)
                {
                    LogWriteLine($"{axis}: next move ({time:0.00}s) below minimum, axis done at {Length(A):0.0} px");
                    return;
                }

                if (time > _remainingMoveSeconds)
                    throw new AutoParkException($"{axis}: move time budget exhausted (requested {time:0.0}s, left {_remainingMoveSeconds:0.0}s)");
                _remainingMoveSeconds -= time;

                // Il comando della velocità (se configurato) va inviato prima di ogni mossa:
                // un altro client potrebbe aver cambiato il preset della montatura.
                rate = Math.Sign(rate) * _MyTelescope.SelectSpeed(_Config, _Config.AutoParkSpeed);
                await _MyTelescope.RotateAxisAsync(axis, rate, time, cancellationToken);
                // Lascia fermare la montatura (latenza del comando di stop, rampa, vibrazioni)
                // prima di misurare, altrimenti lo snapshot coglie il movimento ancora in corso.
                if (settleMs > 0)
                    await Task.Delay(settleMs, cancellationToken);

                var B = await GetMarkerRelativePositionAsync(markerId, cancellationToken);
                var d = (x: B.Item1 - A.Item1, y: B.Item2 - A.Item2);
                var moved = Length(d);
                var curDistance = Length(B);

                LogWriteLine($"{axis} #{iteration}: rate={rate:0.###} time={time:0.00}s moved={moved:0.0}px ({d.x:0},{d.y:0}) distance {Length(A):0.0} -> {curDistance:0.0} px");

                if (curDistance < OnTargetPixels)
                    return;

                if (moved < MinMeasurablePixels)
                {
                    // Se dal tempo per pixel noto ci si aspettava uno spostamento ben visibile,
                    // l'asse non si è mosso: stallo, montatura bloccata o marker sbagliato.
                    if (knownTpp && time / tpp >= 5)
                        throw new AutoParkException($"{axis}: marker did not move after {time:0.00}s (expected ~{time / tpp:0} px): mount stalled?");
                    LogWriteLine($"{axis}: movement too small to measure, axis done at {curDistance:0.0} px");
                    return;
                }

                // La prima mossa può andare nel verso sbagliato (euristica): il controllo di
                // divergenza parte dalla seconda.
                if (iteration > 1 && curDistance > bestDistance * 1.5 + 5)
                    throw new AutoParkException($"{axis}: diverging (distance {curDistance:0.0} px, best {bestDistance:0.0} px)");
                bestDistance = Math.Min(bestDistance, curDistance);

                if (moved > 8)
                {
                    tpp = time / moved;
                    knownTpp = true;
                    savedTravelTime[axis] = tpp;
                }

                // A e B stanno sulla traiettoria del marker (localmente una retta, direzione d).
                // Il punto della retta più vicino al riferimento (origine) è B + f*d con
                // f = -(B·d)/|d|²: frazione della mossa appena fatta da ripetere, negativa se
                // bisogna tornare indietro. Vale per qualsiasi orientamento della traiettoria.
                var f = -(B.Item1 * d.x + B.Item2 * d.y) / (moved * moved);
                if (curDistance >= 8)
                    f *= 0.85; // da lontano non andare oltre il bersaglio

                if (f == 0)
                {
                    LogWriteLine($"{axis}: closest point along this axis reached at {curDistance:0.0} px");
                    return;
                }

                rate *= Math.Sign(f);
                time *= Math.Abs(f);
                A = B;
            }
        }

        private Dictionary<TelescopeAxes, double> savedTravelTime = new Dictionary<TelescopeAxes, double>();
        private string _savedTravelTimeSpeedKey;
    }

    /// <summary>
    /// AutoPark interrotto da un controllo di sicurezza o da un marker non trovato.
    /// </summary>
    internal class AutoParkException : Exception
    {
        public AutoParkException(string message) : base(message) { }
    }
}
