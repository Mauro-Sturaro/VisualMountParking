using ASCOM.DeviceInterface;
using ASCOM.DriverAccess;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Text;

namespace VisualMountParking
{
    /// <summary>
    /// Wrapper for ASCOM Telescope
    /// </summary>
    internal class MyTelescope
    {  
        string _DriverName;
        // Errori delle letture in polling (stato e posizione): solo quando cambiano
        private readonly LogOnChange _pollLog = new LogOnChange("Montatura");
        Telescope _Telescope;
        private Dictionary<TelescopeAxes, IAxisRates> _ValidRates = new Dictionary<TelescopeAxes, IAxisRates>();

        public MyTelescope() { }

        internal string DriverName => _DriverName;

        public bool IsTelescopeConnected
        {
            get
            {
                if (_Telescope == null)
                    return false;
                try
                {
                    var connected = _Telescope.Connected;
                    _pollLog.Success("Connected");
                    return connected;
                }
                catch (Exception ex)
                {
                    // il driver ASCOM può lanciare se la montatura si disconnette a runtime
                    // (es. persa la porta seriale/rete): trattarlo come "non connesso" invece
                    // di propagare, dato che questa property è pollata anche da timerMountStat_Tick
                    _pollLog.Failure($"{ex.GetType().Name}: {ex.Message}", "Connected");
                    return false;
                }
            }
        }

        public TelescopeState TelescopeState
        {
            get
            {
                if (!IsTelescopeConnected)
                    return TelescopeState.Disconnected;
                try
                {
                    TelescopeState state;
                    if (_Telescope.AtPark)
                        state = TelescopeState.AtPark;
                    else if (_Telescope.Slewing || _Telescope.Tracking)
                        state = TelescopeState.Moving;
                    else
                        state = TelescopeState.Quiet;
                    _pollLog.Success("stato");
                    return state;
                }
                catch (Exception ex)
                {
                    // Letta in polling dal timer di stato: un errore del driver non deve
                    // far cadere l'applicazione.
                    _pollLog.Failure($"{ex.GetType().Name}: {ex.Message}", "stato");
                    return TelescopeState.Unknown;
                }
            }
        }

        /// <summary>
        /// Coordinate come riportate dal driver (non verificate: la montatura può aver perso
        /// la posizione). null se non connessa; i singoli valori sono null se il driver non
        /// li fornisce o lancia un errore.
        /// </summary>
        internal MountPosition GetPosition()
        {
            if (!IsTelescopeConnected)
                return null;
            return new MountPosition
            {
                RightAscension = TryRead("RightAscension", () => _Telescope.RightAscension),
                Declination = TryRead("Declination", () => _Telescope.Declination),
                Altitude = TryRead("Altitude", () => _Telescope.Altitude),
                Azimuth = TryRead("Azimuth", () => _Telescope.Azimuth),
                SideOfPier = TryRead("SideOfPier", () => _Telescope.SideOfPier),
                AtPark = TryRead("AtPark", () => _Telescope.AtPark),
            };
        }

        /// <summary>
        /// Ora, tempo siderale e sito come riportati dal driver. Cambiano di rado (o in modo
        /// prevedibile), quindi vanno letti meno spesso della posizione per non caricare la
        /// linea con la montatura. null se non connessa.
        /// </summary>
        internal MountSiteTime GetSiteTime()
        {
            if (!IsTelescopeConnected)
                return null;
            return new MountSiteTime
            {
                PcUtc = DateTime.UtcNow,
                MountUtc = TryRead("UTCDate", () => _Telescope.UTCDate),
                SiderealTime = TryRead("SiderealTime", () => _Telescope.SiderealTime),
                SiteLatitude = TryRead("SiteLatitude", () => _Telescope.SiteLatitude),
                SiteLongitude = TryRead("SiteLongitude", () => _Telescope.SiteLongitude),
                EquatorialSystem = TryRead("EquatorialSystem", () => _Telescope.EquatorialSystem),
            };
        }

        private T? TryRead<T>(string name, Func<T> read) where T : struct
        {
            try
            {
                var value = read();
                _pollLog.Success(name);
                return value;
            }
            catch (Exception ex)
            {
                // Alcuni driver non implementano tutte le proprietà: l'errore viene scritto
                // una volta sola, non a ogni lettura del timer.
                _pollLog.Failure($"{ex.GetType().Name}: {ex.Message}", name);
                return null;
            }
        }

        internal void Disconnect()
        {
            if (_Telescope != null)
            {
                _Telescope.Connected = false;
                _Telescope.Dispose();
                _Telescope = null;
            }
        }

        internal void Connect()
        {
            if(IsTelescopeConnected)
                return;
            if (!string.IsNullOrWhiteSpace(_DriverName))
            {
                if (_Telescope != null)
                {
                    // istanza precedente rimasta agganciata dopo una disconnessione a runtime
                    // (es. IsTelescopeConnected ha rilevato un errore del driver): scartarla
                    // senza propagare ulteriori eccezioni, tanto verrà sostituita subito sotto
                    try { _Telescope.Dispose(); } catch { }
                    _Telescope = null;
                }
                try
                {
                    _Telescope = new Telescope(_DriverName);
                    _Telescope.Connected = true;
                }
                catch
                {
                    // driver creato ma connessione fallita (es. montatura irraggiungibile):
                    // non lasciare _Telescope in uno stato sporco, l'errore va al chiamante
                    _Telescope?.Dispose();
                    _Telescope = null;
                    throw;
                }
            }

        }

        internal void Initialize(string telescopeDriver)
        {
            Disconnect();
            _DriverName = telescopeDriver;
            //Connect();
        }

        internal void StopAnyMovement()
        {

            if (!IsTelescopeConnected)
                return;
            // Ogni comando è indipendente: se uno fallisce si provano comunque gli altri
            try { _Telescope.MoveAxis(TelescopeAxes.axisPrimary, 0); } catch (Exception ex) { AppLog.Warning($"Stop: MoveAxis RA 0 fallito: {ex.Message}"); }
            try { _Telescope.MoveAxis(TelescopeAxes.axisSecondary, 0); } catch (Exception ex) { AppLog.Warning($"Stop: MoveAxis DEC 0 fallito: {ex.Message}"); }
            try { _Telescope.AbortSlew(); } catch (Exception ex) { AppLog.Warning($"Stop: AbortSlew fallito: {ex.Message}"); }
            SetTrackingOff();
        }

        internal void SetTrackingOff()
        {
            if (!IsTelescopeConnected)
                return;
            try
            {
                if (_Telescope.CanSetTracking && _Telescope.Tracking)
                    _Telescope.Tracking = false;
            }
            catch (Exception ex)
            {
                AppLog.Warning($"Tracking non disattivato: {ex.Message}");
            }
        }

        /// <summary>
        /// Prepares a move at the given speed: sends the optional mount command of that speed
        /// (some mounts use only the sign of the MoveAxis rate and take the speed from an
        /// internal preset) and returns the MoveAxis rate (°/s, always positive).
        /// </summary>
        public double SelectSpeed(Config config, MoveSpeed speed)
        {
            var command = config.GetSpeedCommand(speed);
            if (!string.IsNullOrWhiteSpace(command))
                SendCommandBlind(command.Trim(), config.SpeedCommandRaw);
            return Math.Abs(config.GetRate(speed));
        }

        public void SendCommandBlind(string command, bool raw)
        {
            if (!IsTelescopeConnected)
                throw new InvalidOperationException("Mount not connected");
            AppLog.Info($"Mount command: {command} (raw={raw})");
            _Telescope.CommandBlind(command, raw);
        }

        /// <summary>
        /// Starts moving an axis until <see cref="StopAxisAsync"/> is called.
        /// </summary>
        public void StartMoveAxis(TelescopeAxes axis, double rate)
        {
            if (!IsTelescopeConnected)
                throw new InvalidOperationException("Mount not connected");

            if (_Telescope.AtPark)
                throw new InvalidOperationException("Mount is At Park");

            if (!_Telescope.CanMoveAxis(axis))
                throw new InvalidOperationException($"The driver does not support MoveAxis on {axis}");

            var validRate = AdjustTelescopeRate(axis, rate);
            _Telescope.MoveAxis(axis, validRate);
        }

        public async Task StopAxisAsync(TelescopeAxes axis)
        {
            _Telescope.MoveAxis(axis, 0);
            _Telescope.AbortSlew();
            // Senza token: anche se l'operazione è stata annullata il controllo sotto
            // deve essere eseguito (prima un annullamento lo saltava).
            await Task.Delay(100);
            if (_Telescope.Slewing)
            {
                _Telescope.AbortSlew();
                AppLog.Warning($"Asse {axis} ancora in movimento 100 ms dopo lo stop: inviato un secondo AbortSlew");
            }
        }

        public async Task RotateAxisAsync(TelescopeAxes axis, double rate, double time, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            StartMoveAxis(axis, rate);

            var delay = (int)(time * 1000);
            try
            {
                await Task.Delay(delay, cancellationToken);
            }
            finally
            {
                await StopAxisAsync(axis);
            }
        }

        private double AdjustTelescopeRate(TelescopeAxes axis, double desiredRate)
        {
            double maxInf = 0;
            double minSup = int.MaxValue;
            double sign = Math.Sign(desiredRate);
            desiredRate = Math.Abs(desiredRate);


            var allowedRates = GetTelescopeRates(axis);
            if (allowedRates.Count == 0)
                throw new InvalidOperationException($"The driver reports no valid MoveAxis rates for {axis}");

            foreach (IRate rate in allowedRates)
            {
                if (rate.Minimum <= desiredRate && desiredRate <= rate.Maximum)
                    return sign * desiredRate; // the desired rate is inside an allowed interval

                if (rate.Minimum > desiredRate && rate.Minimum < minSup)
                    minSup = rate.Minimum;
                else if (rate.Maximum < desiredRate && rate.Maximum > maxInf)
                    maxInf = rate.Maximum;
            }

            // the desiredRate is NOT valid, calculate the nearest valid value
            if ((desiredRate - maxInf) < (minSup - desiredRate))
                return sign * maxInf;
            else
                return sign * minSup;
        }

        private IAxisRates GetTelescopeRates(TelescopeAxes axis)
        {
            IAxisRates allowed;
            if (!_ValidRates.TryGetValue(axis, out allowed))
            {
                allowed = _Telescope.AxisRates(axis);
                _ValidRates.Add(axis, allowed);
            }
            return allowed;
        }

        public async Task ParkTelescope()
        {
            if (!IsTelescopeConnected)
                return;
            bool isTrackingStatus = _Telescope.CanSetTracking && _Telescope.Tracking;
            if (_Telescope.AtPark && !isTrackingStatus)
                return;

            if (_Telescope.AtPark) // is at park but Tracking is on, clean up tis strange situation
            {
                _Telescope.Unpark();
            }
            SetTrackingOff(); // valid only when unparked
            await Task.Run(() =>
            {
                AppLog.Info("Park: comando inviato alla montatura");
                _Telescope.Park();
                AppLog.Info("Park: comando completato");
            });

        }
 
        public void UnParkTelescope()
        {
            if (!IsTelescopeConnected || !_Telescope.AtPark)
                return;

            _Telescope.Unpark();
            SetTrackingOff();
        }

        internal string GetRatesTxt()
        {
            var sb = new StringBuilder();
            sb.AppendLine("AR rates:");
            PrintRates(sb, _Telescope.AxisRates(TelescopeAxes.axisPrimary));
            sb.AppendLine("\rDEC rates:");
            PrintRates(sb, _Telescope.AxisRates(TelescopeAxes.axisSecondary));
            return sb.ToString();
        }

        private void PrintRates(StringBuilder sb,IAxisRates rates)
        {
            foreach (IRate rate in rates)
            {
                if (rate.Minimum == rate.Maximum)
                    sb.AppendLine($"    {rate.Minimum:0.###}");
                else
                    sb.AppendLine($"    {rate.Minimum:0.###} - {rate.Maximum:0.###}");
            }
        }
    }

    internal class MountPosition
    {
        public double? RightAscension { get; set; } // ore
        public double? Declination { get; set; }    // gradi
        public double? Altitude { get; set; }       // gradi
        public double? Azimuth { get; set; }        // gradi
        public PierSide? SideOfPier { get; set; }
        public bool? AtPark { get; set; }
    }

    internal class MountSiteTime
    {
        public DateTime PcUtc { get; set; }         // ora del PC al momento della lettura
        public DateTime? MountUtc { get; set; }
        public double? SiderealTime { get; set; }   // ore
        public double? SiteLatitude { get; set; }   // gradi
        public double? SiteLongitude { get; set; }  // gradi, positiva a Est
        public EquatorialCoordinateType? EquatorialSystem { get; set; }
    }
}
