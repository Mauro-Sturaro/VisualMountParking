using ASCOM.DeviceInterface;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace VisualMountParking
{
    /// <summary>
    /// Esito di un controllo: Ok = null quando il controllo non è applicabile
    /// (parametri non configurati, dati mancanti, montatura in park).
    /// </summary>
    internal class CheckResult
    {
        public bool? Ok { get; set; }
        public string Details { get; set; }
    }

    /// <summary>
    /// Controlli di coerenza tra quanto riporta la montatura, i parametri del sito e l'ora del PC
    /// (stessa logica dello script di controllo del park usato in osservatorio).
    /// </summary>
    internal static class ParkCheck
    {
        // Tolleranze fisse, come nello script
        private const double TimeToleranceSeconds = 60;
        private const double SiteToleranceDegrees = 0.01;
        private const double SiderealToleranceSeconds = 60;

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>
        /// Verifica che RA/Dec riportati coincidano con quelli calcolati da Alt/Az riportati,
        /// sito configurato e ora del PC; controlla anche ora, tempo siderale e sito della montatura.
        /// </summary>
        public static CheckResult CheckCoordinates(MountPosition pos, MountSiteTime siteTime, Config config, DateTime pcUtc)
        {
            if (!config.SiteLatitude.HasValue || !config.SiteLongitude.HasValue)
                return new CheckResult { Details = "Site latitude/longitude not configured (Settings > Park check)" };
            if (pos == null)
                return new CheckResult();
            if (pos.AtPark == true)
                return new CheckResult { Details = "Mount at park: check skipped, some mounts do not update RA/Dec while parked" };
            if (!pos.RightAscension.HasValue || !pos.Declination.HasValue || !pos.Altitude.HasValue || !pos.Azimuth.HasValue)
                return new CheckResult { Details = "Coordinates not available from the driver" };

            var lat = config.SiteLatitude.Value;
            var lon = config.SiteLongitude.Value;

            var problems = new List<string>();
            var sb = new StringBuilder();

            // RA/Dec attesi da Alt/Az riportati, sito configurato e ora del PC
            var expLst = LocalSiderealTime(pcUtc, lon);
            var (haExp, decExp) = AltAzToHaDec(pos.Altitude.Value, pos.Azimuth.Value, lat);
            var raExp = Wrap24(expLst - haExp);
            var sep = Separation(pos.RightAscension.Value, pos.Declination.Value, raExp, decExp);
            if (sep > config.CoordinatesTolerance)
                problems.Add($"RA/Dec {F(sep, 2)}° from the values computed from Alt/Az, site and PC time");
            sb.AppendLine($"Expected RA={F(raExp, 4)}h Dec={F(decExp, 2)}°, offset {F(sep, 2)}° (tolerance {F(config.CoordinatesTolerance, 2)}°)");

            if (siteTime != null)
            {
                if (siteTime.MountUtc.HasValue)
                {
                    var dTime = (siteTime.MountUtc.Value - siteTime.PcUtc).TotalSeconds;
                    if (Math.Abs(dTime) > TimeToleranceSeconds)
                        problems.Add($"mount time differs from PC by {F(dTime, 0)} s");
                    sb.AppendLine($"Mount UTC - PC UTC = {F(dTime, 1)} s");
                }
                if (siteTime.SiderealTime.HasValue)
                {
                    var dLst = Wrap12(siteTime.SiderealTime.Value - LocalSiderealTime(siteTime.PcUtc, lon)) * 3600;
                    if (Math.Abs(dLst) > SiderealToleranceSeconds)
                        problems.Add($"sidereal time differs by {F(dLst, 0)} s");
                    sb.AppendLine($"Mount LST - expected LST = {F(dLst, 1)} s");
                }
                if (siteTime.SiteLatitude.HasValue && Math.Abs(siteTime.SiteLatitude.Value - lat) > SiteToleranceDegrees)
                    problems.Add($"mount latitude {F(siteTime.SiteLatitude.Value, 4)} instead of {F(lat, 4)}");
                if (siteTime.SiteLongitude.HasValue && Math.Abs(Wrap180(siteTime.SiteLongitude.Value - lon)) > SiteToleranceDegrees)
                    problems.Add($"mount longitude {F(siteTime.SiteLongitude.Value, 4)} instead of {F(lon, 4)}");
                if (siteTime.SiteLatitude.HasValue && siteTime.SiteLongitude.HasValue)
                    sb.AppendLine($"Mount site Lat={F(siteTime.SiteLatitude.Value, 4)} Lon={F(siteTime.SiteLongitude.Value, 4)}");
                if (siteTime.EquatorialSystem == EquatorialCoordinateType.equJ2000)
                    sb.AppendLine("Note: the mount reports J2000 coordinates, the check computes JNow (precession adds some tenths of a degree)");
            }

            var header = problems.Count == 0 ? "OK" : "ANOMALY: " + string.Join("; ", problems);
            return new CheckResult { Ok = problems.Count == 0, Details = header + Environment.NewLine + sb.ToString().TrimEnd() };
        }

        /// <summary>
        /// Alt/Az riportati coincidono con la posizione di park configurata?
        /// </summary>
        public static CheckResult CheckParkPosition(MountPosition pos, Config config)
        {
            if (!config.ParkAltitude.HasValue || !config.ParkAzimuth.HasValue)
                return new CheckResult { Details = "Park position not configured (Settings > Park check)" };
            if (pos == null || !pos.Altitude.HasValue || !pos.Azimuth.HasValue)
                return new CheckResult();

            var dAlt = pos.Altitude.Value - config.ParkAltitude.Value;
            var dAz = Wrap180(pos.Azimuth.Value - config.ParkAzimuth.Value);
            var tol = config.ParkPositionTolerance;
            var ok = Math.Abs(dAlt) <= tol && Math.Abs(dAz) <= tol;
            var details = $"Park Alt={F(config.ParkAltitude.Value, 2)}° Az={F(config.ParkAzimuth.Value, 2)}°, offset Alt {F(dAlt, 2)}° Az {F(dAz, 2)}° (tolerance {F(tol, 2)}°)";
            if (pos.AtPark == true)
                details += Environment.NewLine + "Mount at park: values may be frozen at the last park";
            return new CheckResult { Ok = ok, Details = details };
        }

        #region Astronomia

        /// <summary>Tempo siderale medio di Greenwich, in ore.</summary>
        public static double Gmst(DateTime utc)
        {
            var jd = utc.ToOADate() + 2415018.5;
            var d = jd - 2451545.0;
            return Wrap24(18.697374558 + 24.06570982441908 * d);
        }

        /// <summary>Tempo siderale locale in ore (longitudine positiva a Est).</summary>
        public static double LocalSiderealTime(DateTime utc, double longitude) => Wrap24(Gmst(utc) + longitude / 15.0);

        /// <summary>
        /// Angolo orario (ore, -12..+12) e declinazione (gradi) da Alt/Az (azimut da Nord verso Est).
        /// </summary>
        public static (double ha, double dec) AltAzToHaDec(double altDeg, double azDeg, double latDeg)
        {
            const double r = Math.PI / 180;
            var alt = altDeg * r;
            var az = azDeg * r;
            var phi = latDeg * r;
            var sinDec = Math.Sin(phi) * Math.Sin(alt) + Math.Cos(phi) * Math.Cos(alt) * Math.Cos(az);
            var dec = Math.Asin(Math.Max(-1.0, Math.Min(1.0, sinDec))) / r;
            var ha = Math.Atan2(-Math.Sin(az) * Math.Cos(alt),
                                Math.Cos(phi) * Math.Sin(alt) - Math.Sin(phi) * Math.Cos(alt) * Math.Cos(az)) / r / 15;
            return (Wrap12(ha), dec);
        }

        /// <summary>Distanza angolare in gradi (RA in ore, Dec in gradi), affidabile anche vicino al polo.</summary>
        public static double Separation(double ra1, double dec1, double ra2, double dec2)
        {
            const double r = Math.PI / 180;
            var c = Math.Sin(dec1 * r) * Math.Sin(dec2 * r) +
                    Math.Cos(dec1 * r) * Math.Cos(dec2 * r) * Math.Cos((ra1 - ra2) * 15 * r);
            return Math.Acos(Math.Max(-1.0, Math.Min(1.0, c))) / r;
        }

        public static double Wrap24(double h) => ((h % 24) + 24) % 24;

        public static double Wrap12(double h)
        {
            var x = Wrap24(h);
            return x > 12 ? x - 24 : x;
        }

        public static double Wrap180(double d)
        {
            var x = ((d % 360) + 360) % 360;
            return x > 180 ? x - 360 : x;
        }

        #endregion

        private static string F(double x, int decimals) => x.ToString("F" + decimals, Inv);
    }
}
