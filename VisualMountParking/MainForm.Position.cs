using ASCOM.DeviceInterface;
using System;
using System.Windows.Forms;

namespace VisualMountParking
{
    // Riquadro "Position (from mount)": coordinate riportate dal driver e loro verifica.
    public partial class MainForm
    {
        private void timerMountStat_Tick(object sender, EventArgs e)
        {
            // aggiorna in polling i bottoni in funzione dello stato della montatura
            UpdateMovementButtons();
            UpdatePositionDisplay();
        }

        // Ora/sito della montatura: letti ogni SiteTimeRefresh invece che a ogni tick
        private MountSiteTime _siteTime;
        private DateTime _siteTimeReadAt = DateTime.MinValue;
        private static readonly TimeSpan SiteTimeRefresh = TimeSpan.FromSeconds(10);
        private readonly ToolTip _positionToolTip = new ToolTip { AutoPopDelay = 30000 };

        private void UpdatePositionDisplay()
        {
            var pos = _MyTelescope?.GetPosition();
            lblRaValue.Text = FormatHours(pos?.RightAscension);
            lblDecValue.Text = FormatDegrees(pos?.Declination, signed: true);
            lblAltValue.Text = FormatDegrees(pos?.Altitude, signed: true);
            lblAzValue.Text = FormatDegrees(pos?.Azimuth, signed: false);
            lblPierValue.Text = FormatPierSide(pos?.SideOfPier);

            if (pos == null)
            {
                _siteTime = null;
                _siteTimeReadAt = DateTime.MinValue;
            }
            else if (DateTime.UtcNow - _siteTimeReadAt > SiteTimeRefresh)
            {
                _siteTime = _MyTelescope.GetSiteTime();
                _siteTimeReadAt = DateTime.UtcNow;
            }

            // RA/Dec in rosso se incoerenti con Alt/Az, sito configurato e ora del PC
            var coords = pos == null || config == null ? new CheckResult() : ParkCheck.CheckCoordinates(pos, _siteTime, config, DateTime.UtcNow);
            var coordsColor = coords.Ok == false ? Theme.Palette.Danger : Theme.Palette.Text;
            lblRaValue.ForeColor = lblDecValue.ForeColor = coordsColor;
            SetToolTip(coords.Details, lblRaValue, lblDecValue, lblRaCaption, lblDecCaption);

            // Alt/Az in verde se coincidono con la posizione di park configurata
            var park = pos == null || config == null ? new CheckResult() : ParkCheck.CheckParkPosition(pos, config);
            var parkColor = park.Ok == true ? Theme.Palette.Success : Theme.Palette.Text;
            lblAltValue.ForeColor = lblAzValue.ForeColor = parkColor;
            SetToolTip(park.Details, lblAltValue, lblAzValue, lblAltCaption, lblAzCaption);
        }

        private void SetToolTip(string text, params Control[] controls)
        {
            foreach (var c in controls)
            {
                // Riassegnare lo stesso testo a ogni tick farebbe sfarfallare il tooltip aperto
                if (_positionToolTip.GetToolTip(c) != (text ?? ""))
                    _positionToolTip.SetToolTip(c, text);
            }
        }

        private const string NoValue = "—";

        private static string FormatHours(double? hours)
        {
            if (!hours.HasValue || double.IsNaN(hours.Value))
                return NoValue;
            var totalSeconds = (long)Math.Round(hours.Value * 3600);
            totalSeconds = ((totalSeconds % 86400) + 86400) % 86400;
            return $"{totalSeconds / 3600:00}h{totalSeconds / 60 % 60:00}m{totalSeconds % 60:00}s";
        }

        private static string FormatDegrees(double? degrees, bool signed)
        {
            if (!degrees.HasValue || double.IsNaN(degrees.Value))
                return NoValue;
            var value = degrees.Value;
            var sign = value < 0 ? "-" : (signed ? "+" : "");
            var totalSeconds = (long)Math.Round(Math.Abs(value) * 3600);
            var d = totalSeconds / 3600;
            return signed
                ? $"{sign}{d:00}°{totalSeconds / 60 % 60:00}'{totalSeconds % 60:00}\""
                : $"{sign}{d:000}°{totalSeconds / 60 % 60:00}'{totalSeconds % 60:00}\"";
        }

        private static string FormatPierSide(PierSide? side)
        {
            switch (side)
            {
                case PierSide.pierEast: return "East";
                case PierSide.pierWest: return "West";
                case PierSide.pierUnknown: return "Unknown";
                default: return NoValue;
            }
        }
    }
}
