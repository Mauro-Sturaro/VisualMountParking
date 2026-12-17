using ASCOM.DeviceInterface;
using Emgu.CV.Ocl;
using System;
using System.Diagnostics;
using System.Diagnostics.Contracts;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using VisualMountParking.Markers;
using VisualMountParking.Properties;

namespace VisualMountParking
{


    public partial class MainForm : Form
    {
        readonly WebUtils _WebUtils = new WebUtils();
        private AutoPark _vpDriver;
        private MarkerMatchEngine _markersFinder;
        private MyTelescope _MyTelescope;

        public MainForm()
        {
            InitializeComponent();
            // Stato della connessione a fianco della caption "Mount", centrato in verticale
            // (indipendente da font e DPI)
            lblConnectionStatus.Left = lblCardConnection.Right + 6;
            lblConnectionStatus.Top = lblCardConnection.Top + (lblCardConnection.Height - lblConnectionStatus.Height) / 2;
            this.Icon = Resources._2bs_logo;
            ApplyTheme(Theme.GetSystemTheme());
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.ApplyDarkTitleBar(this, Theme.Current == AppThemeMode.Dark);
        }

        private void btThemeToggle_Click(object sender, EventArgs e)
        {
            var mode = Theme.Current == AppThemeMode.Dark ? AppThemeMode.Light : AppThemeMode.Dark;
            ApplyTheme(mode);
            config.DarkTheme = mode == AppThemeMode.Dark;
            config.Save();
        }

        private void ApplyTheme(AppThemeMode mode)
        {
            Theme.ApplyColors(this, mode);
            Theme.ApplyDarkTitleBar(this, mode == AppThemeMode.Dark);
            UpdateThemeToggleIcon();
            UpdateImageSizeIcon();
            pnlImageBorder.BackColor = Theme.Palette.Surface;
            foreach (var caption in new[] { lblRaCaption, lblDecCaption, lblAltCaption, lblAzCaption, lblPierCaption })
                caption.ForeColor = Theme.Palette.TextSecondary;
            UpdateMovementButtons();
        }

        private void UpdateThemeToggleIcon()
        {
            var source = Theme.Current == AppThemeMode.Dark ? Resources.moon_icon : Resources.sun_icon;
            SetTintedIcon(btThemeToggle, source);
        }

        private void UpdateImageSizeIcon()
        {
            var source = chkImageSize.Checked ? Resources.expand : Resources.compress;
            SetTintedIcon(chkImageSize, source);
        }

        private static void SetTintedIcon(ButtonBase control, Bitmap source)
        {
            var previous = control.Image;
            control.Image = Theme.Tint(source, Theme.Palette.Text);
            previous?.Dispose();
        }

        private Config config;

        private async void MainForm_Load(object sender, EventArgs e)
        {

            cmbImageToShow.SelectedIndex = 0;
            cmbReferenceImage.SelectedIndex = 0;

            config = Config.Load();

            chkImageSize.Checked = config.AutosizeImage ?? true;
            numMoveSeconds.Value = Math.Max(numMoveSeconds.Minimum, Math.Min(numMoveSeconds.Maximum, (decimal)config.ManualMoveSeconds));
            _holdWatchdog.Tick += HoldWatchdog_Tick;
            foreach (var b in new Control[] { btRaLow, btRaHigh, btDecLow, btDecHigh })
                _controlToolTip.SetToolTip(b, $"Moves while the button is held down (max {MaxHoldTime.TotalSeconds:0} s)");
            foreach (var b in new Control[] { btRaLow2, btRaHigh2, btDecLow2, btDecHigh2 })
                _controlToolTip.SetToolTip(b, "Moves for the time set below");
            _controlToolTip.SetToolTip(numMoveSeconds, "Duration of the double-arrow moves (seconds)");
            _controlToolTip.SetToolTip(chkFast, "Use the Fast speed instead of the Slow one (Settings > Telescope)");
            if (config.DarkTheme.HasValue)
                ApplyTheme(config.DarkTheme.Value ? AppThemeMode.Dark : AppThemeMode.Light);

            _markersFinder = new MarkerMatchEngine(config.ReferenceImage1);

            _MyTelescope?.Disconnect();
            _MyTelescope = new MyTelescope();
            _MyTelescope.Initialize(config.TelescopeDriver);

            _vpDriver = new AutoPark();
            _vpDriver.Initialize(config, _markersFinder, _MyTelescope);

            UpdateMovementButtons();

            _vpDriver.ImageChanged += _vpDriver_ImageChanged;
            _vpDriver.PositionChecked += _vpDriver_PositionChecked;

            await _vpDriver.UpdateImageAndPosition();
            timerImage.Enabled = true;
        }

        private void _vpDriver_ImageChanged(object sender, ImageChangedEventArgs e)
        {
            if (_ImageToShow == ImageToShow.LiveTracking)
            {
                picCurrent.Image = (Image)e.NewImage.Clone(); //ToDo evitare la copia
            }
            else if (_ImageToShow == ImageToShow.LiveAllMarkers)
            {
                var newImage = (Bitmap)e.NewImage.Clone();
                picCurrent.Image = (Image)_markersFinder.ShowAllMarkers(newImage).Clone();
            }
        }

        private async Task RefreshImage()
        {
            await _vpDriver.UpdateImageAndPosition();
            picCurrent.Invalidate();
        }

        // Il bordo segue ogni analisi dell'immagine, anche quelle fatte dall'AutoPark mentre
        // il timer è fermo.
        private void _vpDriver_PositionChecked(object sender, EventArgs e)
        {
            if (IsDisposed || Disposing)
                return;
            if (InvokeRequired)
            {
                BeginInvoke((Action)UpdateImageBorder);
                return;
            }
            UpdateImageBorder();
        }

        private void UpdateImageBorder()
        {
            if (_vpDriver.InRange.HasValue)
                pnlImageBorder.BackColor = _vpDriver.InRange.Value ? Color.DarkSeaGreen : Color.DarkSalmon;
            else
                pnlImageBorder.BackColor = Theme.Palette.Surface;
        }

        private void GetStretch(PictureBox pb, out double stretchX, out double stretchY, out int shiftX, out int shiftY)
        {

            if (pb.Image == null || pb.SizeMode == PictureBoxSizeMode.Normal)
            {
                stretchX = 1;
                stretchY = 1;
                shiftX = 0;
                shiftY = 0;
            }
            else
            {
                var rr = GetZoomImageRectangle(pb.ClientRectangle, pb.Image.Size);

                stretchX = (double)rr.Width / pb.Image.Width;
                stretchY = (double)rr.Height / pb.Image.Height;
                shiftX = rr.X;
                shiftY = rr.Y;
            }
        }

        /// <summary>
        /// Rettangolo in cui la PictureBox disegna l'immagine in modalità Zoom: l'immagine viene
        /// scalata per stare tutta nel controllo mantenendo le proporzioni, e centrata. Stesso
        /// calcolo (con gli stessi arrotondamenti) della proprietà interna
        /// PictureBox.ImageRectangle, che prima veniva letta via reflection.
        /// </summary>
        internal static Rectangle GetZoomImageRectangle(Rectangle client, Size image)
        {
            if (image.Width <= 0 || image.Height <= 0)
                return client;
            float ratio = Math.Min((float)client.Width / image.Width, (float)client.Height / image.Height);
            var width = (int)(image.Width * ratio);
            var height = (int)(image.Height * ratio);
            return new Rectangle((client.Width - width) / 2, (client.Height - height) / 2, width, height);
        }

        static readonly Pen penOk1 = new Pen(Color.DarkGreen, 3);
        static readonly Pen penOk2 = new Pen(Color.LightGreen, 1);
        static readonly Pen penRef1 = new Pen(Color.DarkBlue, 3);
        static readonly Pen penRef2 = new Pen(Color.LightBlue, 1);
        static readonly Pen penBad1 = new Pen(Color.DarkRed, 3);
        static readonly Pen penBad2 = new Pen(Color.LightPink, 1);

        static readonly Font drawFont = new Font("Arial", 10);
        static readonly SolidBrush drawBrush = new SolidBrush(Color.Gold);
        static readonly Brush txtBackground = new SolidBrush(Color.FromArgb(100, 0, 0, 0));


        private void picCurrent_Paint(object sender, PaintEventArgs e)
        {
            if (picCurrent.Image == null)
                return;

            if (_ImageToShow == ImageToShow.LiveAllMarkers)
                return;

            DrawOverlay((PictureBox)sender, e.Graphics);
        }

        private void DrawOverlay(PictureBox sender, Graphics g)
        {
            GetStretch(sender, out var stretchX, out var stretchY, out var shiftX, out var shiftY);

            foreach (var zoneMatch in _vpDriver.GetZoneMatch())
            {
                var sp = zoneMatch.Source;
                var tp = zoneMatch.Target;

                var x = (int)((sp == null ? tp.X : sp.X) * stretchX) + shiftX;
                var y = (int)((sp == null ? tp.Y : sp.Y) * stretchY) + shiftY;

                if (sp != null && tp != null && sp.X == tp.X && sp.Y == tp.Y)
                {
                    // Green cross
                    DrawMarker(g, penOk1, x, y);
                    DrawMarker(g, penOk2, x, y);
                    if (ShowingOriginal)
                    {
                        var msg = $"id={tp.Id}";
                        DrawStringWithBackground(g, x, y, msg);
                    }
                }
                else
                {
                    if (sp != null)
                    {
                        if (ShowingOriginal || tp != null)
                        {
                            // Blue cross
                            DrawMarker(g, penRef1, x, y);
                            DrawMarker(g, penRef2, x, y);

                            if (ShowingOriginal)
                            {
                                var msg = $"id={sp.Id}";
                                DrawStringWithBackground(g, x, y, msg);
                            }
                        }
                    }
                    if (tp != null)
                    {
                        // Red Cross
                        var x1 = (int)(tp.X * stretchX) + shiftX;
                        var y1 = (int)(tp.Y * stretchY) + shiftY;

                        DrawMarker2(g, penBad1, x1, y1);
                        DrawMarker2(g, penBad2, x1, y1);
                        if (sp != null)
                        {
                            if (!ShowingOriginal)
                            {
                                var msg = $"{tp.X - sp.X},{tp.Y - sp.Y}";
                                DrawStringWithBackground(g, x1, y1, msg);
                            }
                        }
                        g.DrawLine(penBad2, x1, y1, x, y);
                    }
                }
            }
        }

        private static void DrawMarker(Graphics g, Pen pen, int x, int y)
        {
            var delta = 5;
            g.DrawLine(pen, x - delta, y, x + delta, y);
            g.DrawLine(pen, x, y - delta, x, y + delta);
        }
        private static void DrawMarker2(Graphics g, Pen pen, int x, int y)
        {
            var delta = 4;
            g.DrawLine(pen, x - delta, y - delta, x + delta, y + delta);
            g.DrawLine(pen, x + delta, y - delta, x - delta, y + delta);
        }


        private static void DrawStringWithBackground(Graphics g, int x, int y, string msg)
        {
            var txtSize = g.MeasureString(msg, drawFont);
            var txtX = x + 6;
            var txtY = y + 6;
            g.FillRectangle(txtBackground, txtX, txtY, txtSize.Width, txtSize.Height);
            g.DrawString(msg, drawFont, drawBrush, txtX, txtY);
        }

        private void chkImageSize_CheckedChanged(object sender, EventArgs e)
        {
            picCurrent.SizeMode = chkImageSize.Checked ? PictureBoxSizeMode.Zoom : PictureBoxSizeMode.Normal;
            UpdateImageSizeIcon();
            picCurrent.Invalidate();

            config.AutosizeImage = chkImageSize.Checked;
            config.Save();
        }

        private void btSettings_Click(object sender, EventArgs e)
        {
            using (var f = new SettingsForm())
            {

                f.Config = config.Clone();
                f.MainTelescope = _MyTelescope;
                var previousDriver = config.TelescopeDriver;
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    config = f.Config;
                    if (cmbReferenceImage.SelectedIndex == 0)
                        _markersFinder = new MarkerMatchEngine(config.ReferenceImage1);
                    else
                        _markersFinder = new MarkerMatchEngine(config.ReferenceImage2);

                    // La montatura si disconnette solo se è cambiato il driver: prima ogni Apply
                    // la disconnetteva, anche per modifiche che non la riguardano.
                    if (!string.Equals(previousDriver, config.TelescopeDriver, StringComparison.OrdinalIgnoreCase))
                    {
                        AppLog.Info($"Telescope driver changed from '{previousDriver}' to '{config.TelescopeDriver}': disconnecting");
                        _MyTelescope?.StopAnyMovement();
                        _MyTelescope?.Disconnect();
                        _MyTelescope = new MyTelescope();
                        _MyTelescope.Initialize(config.TelescopeDriver);
                    }

                    _vpDriver.Initialize(config, _markersFinder, _MyTelescope);
                    UpdateMovementButtons();
                    UpdatePositionDisplay();
                }
            }
        }

        bool ShowingOriginal = false;
        private void picCurrent_MouseDown(object sender, MouseEventArgs e)
        {
            if (cmbReferenceImage.SelectedIndex == 0)
            {
                _ImageToShow = ImageToShow.Reference1;
                picCurrent.Image = config.ReferenceImage1;
            }
            else
            {
                _ImageToShow = ImageToShow.Reference2;
                picCurrent.Image = config.ReferenceImage2;
            }
        }

        private void picCurrent_MouseUp(object sender, MouseEventArgs e)
        {
            cmbImageToShow_SelectedIndexChanged(null, null);
        }

        private async void btLightON_ClickAsync(object sender, EventArgs e)
        {
            await SendLightCommandAsync(btLightON, config.LightOnCommand, "Light ON");
        }

        private async void btLightOFF_Click(object sender, EventArgs e)
        {
            await SendLightCommandAsync(btLightOFF, config.LightOffCommand, "Light OFF");
        }

        private async Task SendLightCommandAsync(Button button, CommandUri command, string name)
        {
            if (command == null || string.IsNullOrWhiteSpace(command.Uri))
                return;
            button.Enabled = false;
            try
            {
                using (var result = await _WebUtils.RunCommandURIAsync(command))
                {
                    if (result.IsSuccessStatusCode)
                        AppLog.Info($"{name}: comando inviato ({(int)result.StatusCode})");
                    else
                        AppLog.Warning($"{name}: HTTP {(int)result.StatusCode} {result.ReasonPhrase} da '{WebUtils.MaskSecrets(command.Uri)}'");
                }
            }
            catch (Exception ex)
            {
                AppLog.Error($"{name}: comando non inviato a '{WebUtils.MaskSecrets(command.Uri)}'", ex);
            }
            button.Enabled = true;
        }

        CancellationTokenSource _CancellationTokenSource = new CancellationTokenSource();

        // Frecce doppie: movimento per la durata impostata nel blocco Mount control
        private void btRaLow2_Click(object sender, EventArgs e) => TimedMove((Button)sender, TelescopeAxes.axisPrimary, -1);
        private void btRaHigh2_Click(object sender, EventArgs e) => TimedMove((Button)sender, TelescopeAxes.axisPrimary, 1);
        private void btDecLow2_Click(object sender, EventArgs e) => TimedMove((Button)sender, TelescopeAxes.axisSecondary, -1);
        private void btDecHigh2_Click(object sender, EventArgs e) => TimedMove((Button)sender, TelescopeAxes.axisSecondary, 1);

        private MoveSpeed SelectedSpeed => chkFast.Checked ? MoveSpeed.Fast : MoveSpeed.Slow;

        private async void TimedMove(Button button, TelescopeAxes axis, int sign)
        {
            if (MoveButtonsActive)
                return;
            MoveButtonsActive = true;
            SetArrowActive(button, true);
            UpdateMovementButtons();
            try
            {
                var rate = _MyTelescope.SelectSpeed(config, SelectedSpeed);
                await RotateAxis(axis, sign * rate, (double)numMoveSeconds.Value);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, ex.GetType().Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetArrowActive(button, false);
                MoveButtonsActive = false;
                UpdateMovementButtons();
            }
        }

        // Frecce singole: la montatura si muove finché il pulsante resta premuto. Usata da
        // remoto, il rilascio può non arrivare mai (connessione caduta, finestra che perde il
        // focus): il movimento si ferma anche se il puntatore esce dal pulsante, se il pulsante
        // perde il mouse, se la finestra perde il focus e comunque dopo MaxHoldTime.
        private static readonly TimeSpan MaxHoldTime = TimeSpan.FromSeconds(10);
        private readonly System.Windows.Forms.Timer _holdWatchdog = new System.Windows.Forms.Timer { Interval = 100 };
        private readonly ToolTip _controlToolTip = new ToolTip();
        private Button _holdButton;
        private TelescopeAxes _holdAxis;
        private DateTime _holdStartedAt;

        private void ArrowHold_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || _holdButton != null || MoveButtonsActive)
                return;
            var button = (Button)sender;
            TelescopeAxes axis;
            int sign;
            if (button == btRaLow) { axis = TelescopeAxes.axisPrimary; sign = -1; }
            else if (button == btRaHigh) { axis = TelescopeAxes.axisPrimary; sign = 1; }
            else if (button == btDecLow) { axis = TelescopeAxes.axisSecondary; sign = -1; }
            else { axis = TelescopeAxes.axisSecondary; sign = 1; }

            _holdButton = button;
            _holdAxis = axis;
            MoveButtonsActive = true;
            try
            {
                var rate = _MyTelescope.SelectSpeed(config, SelectedSpeed);
                _MyTelescope.StartMoveAxis(axis, sign * rate);
            }
            catch (Exception ex)
            {
                _holdButton = null;
                MoveButtonsActive = false;
                try { _MyTelescope.StopAnyMovement(); } catch { }
                UpdateMovementButtons();
                MessageBox.Show(ex.Message, ex.GetType().Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            // Il pulsante potrebbe essere già stato rilasciato mentre si avviava il movimento
            if (!button.Capture && (Control.MouseButtons & MouseButtons.Left) == 0)
            {
                StopHold(null);
                return;
            }
            _holdStartedAt = DateTime.UtcNow;
            _holdWatchdog.Start();
            SetArrowActive(button, true);
            UpdateMovementButtons();
        }

        private void ArrowHold_MouseUp(object sender, MouseEventArgs e) => StopHold(null);

        private void ArrowHold_Release(object sender, EventArgs e) => StopHold(null);

        private void MainForm_Deactivate(object sender, EventArgs e)
        {
            if (_holdButton != null)
                StopHold("window lost focus");
        }

        private void HoldWatchdog_Tick(object sender, EventArgs e)
        {
            if (_holdButton == null)
            {
                _holdWatchdog.Stop();
                return;
            }
            if (DateTime.UtcNow - _holdStartedAt >= MaxHoldTime)
            {
                StopHold($"safety time limit ({MaxHoldTime.TotalSeconds:0} s) reached");
                MessageBox.Show(this, $"The movement was stopped after {MaxHoldTime.TotalSeconds:0} seconds for safety.\r\nUse the double arrows for longer moves.",
                    "Mount control", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void StopHold(string reason)
        {
            var button = _holdButton;
            if (button == null)
                return;
            _holdButton = null;
            _holdWatchdog.Stop();
            if (reason != null)
                AppLog.Warning($"Manual move stopped: {reason}");
            try
            {
                await _MyTelescope.StopAxisAsync(_holdAxis);
            }
            catch (Exception ex)
            {
                AppLog.Error($"Manual move: stop failed, stopping any movement: {ex.Message}");
                try { _MyTelescope.StopAnyMovement(); } catch { }
            }
            SetArrowActive(button, false);
            MoveButtonsActive = false;
            UpdateMovementButtons();
        }

        private void SetArrowActive(Button button, bool active)
        {
            var palette = Theme.Palette;
            button.BackColor = active ? palette.AccentBackground : palette.Surface;
            button.ForeColor = active ? palette.Accent : palette.Text;
            button.FlatAppearance.BorderColor = active ? palette.Accent : palette.Border;
        }

        private void numMoveSeconds_ValueChanged(object sender, EventArgs e)
        {
            if (config == null || config.ManualMoveSeconds == (double)numMoveSeconds.Value)
                return;
            config.ManualMoveSeconds = (double)numMoveSeconds.Value;
            config.Save();
        }

        private async Task RotateAxis(TelescopeAxes axis, double rate, double time)
        {
            _CancellationTokenSource = new CancellationTokenSource();
            try
            {
                await _MyTelescope.RotateAxisAsync(axis, rate, time, _CancellationTokenSource.Token);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, ex.GetType().Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            await RefreshImage();
        }

        private void btConnect_Click(object sender, EventArgs e)
        {
            try
            {
                if (_MyTelescope.IsTelescopeConnected)
                    _MyTelescope.Disconnect();
                else
                    _MyTelescope.Connect();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, ex.GetType().Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            UpdateMovementButtons();
            UpdatePositionDisplay();
        }

        private void UpdateMovementButtons()
        {
            bool canMove;
            var palette = Theme.Palette;
            bool connected = _MyTelescope != null && _MyTelescope.IsTelescopeConnected;

            if (connected)
            {
                btConnect.Text = "Disconnect";
                lblConnectionStatus.Text = "Connected";
                lblConnectionStatus.ForeColor = palette.Success;
                btPark.Enabled = true;
                var state = _MyTelescope.TelescopeState;
                if (state == TelescopeState.AtPark)
                {
                    btPark.Text = "Unpark";
                    canMove = false;
                }
                else
                {
                    btPark.Text = "Park";
                    // Stato non leggibile (errore del driver): niente movimenti finché non torna valido
                    canMove = state != TelescopeState.Unknown;
                }
                SetMoving(state == TelescopeState.Moving);
            }
            else
            {
                btConnect.Text = "Connect";
                lblConnectionStatus.Text = "Disconnected";
                lblConnectionStatus.ForeColor = palette.TextSecondary;
                btPark.Enabled = false;
                canMove = false;
                SetMoving(false);
            }

            // STOP sempre disponibile con la montatura connessa
            btSTOP.Enabled = connected;
            MoveButtonsEnabled( canMove && !MoveButtonsActive);
            // Niente cambi di configurazione (camera, driver) mentre la montatura si sta muovendo
            btSettings.Enabled = !MoveButtonsActive;
        }

        private void MoveButtonsEnabled(bool enabled)
        {
            btAutoPark.Enabled = enabled;
            // La freccia tenuta premuta non va mai disabilitata, neanche per un istante:
            // perderebbe il mouse e il movimento si fermerebbe subito
            foreach (var b in new Control[] { btRaLow2, btRaLow, btRaHigh, btRaHigh2, btDecLow2, btDecLow, btDecHigh, btDecHigh2 })
                if (b != _holdButton)
                    b.Enabled = enabled;
        }

        private bool MoveButtonsActive;

        private void SetMoving(bool moving)
        {
            var palette = Theme.Palette;
            if (moving)
            {
                btSTOP.BackColor = palette.Danger;
                btSTOP.ForeColor = palette.OnDanger;
            }
            else
            {
                btSTOP.BackColor = palette.DangerBackground;
                btSTOP.ForeColor = palette.Danger;
            }
        }

        private void btCancel_Click(object sender, EventArgs e)
        {
            StopHold(null);
            _MyTelescope.StopAnyMovement(); // per sicurezza
            _CancellationTokenSource.Cancel();
            _MyTelescope.StopAnyMovement(); // per sicurezza
        }

        bool loading = false;
        private async void timerImage_Tick(object sender, EventArgs e)
        {
            if (loading || ShowingOriginal)
                return;
            loading = true;
            await RefreshImage();
            loading = false;
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            timerImage.Stop();
            timerMountStat.Stop();
            // Fermare eventuali movimenti in corso prima di disconnettere: alcuni driver non
            // interrompono un MoveAxis alla disconnessione.
            try
            {
                _CancellationTokenSource?.Cancel();
                _MyTelescope?.StopAnyMovement();
                _MyTelescope?.Disconnect();
            }
            catch (Exception ex)
            {
                AppLog.Warning($"Chiusura: stop o disconnessione della montatura falliti: {ex.Message}");
            }
        }

        private async void btPark_Click(object sender, EventArgs e)
        {
            try
            {
                if (_MyTelescope.TelescopeState != TelescopeState.AtPark)
                    await _MyTelescope.ParkTelescope();
                else
                    _MyTelescope.UnParkTelescope();
                UpdateMovementButtons();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, ex.GetType().Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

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

        private async void btAutoPark_Click(object sender, EventArgs e)
        {
            
            MoveButtonsActive=true;

            _CancellationTokenSource?.Cancel();
            _CancellationTokenSource = new CancellationTokenSource();
            UpdateMovementButtons();
            ShowLog();
            _vpDriver.Logger = LogWriter;
            // Il timer dell'immagine resta attivo: l'AutoPark acquisisce solo dopo ogni mossa,
            // e senza il timer la vista resterebbe ferma per tutta la durata dei movimenti,
            // impedendo all'operatore di accorgersi di un problema e premere STOP.
            // Le misure dell'AutoPark scaricano comunque un fotogramma proprio dopo aver
            // preso il lock: al massimo attendono un'acquisizione del timer già in corso.
            try
            {
                var success = await _vpDriver.SlaveToReference(_CancellationTokenSource.Token);
                if (!success)
                    MessageBox.Show(this, "AutoPark finished but the markers are NOT within tolerance.\r\nCheck the log before parking.",
                        "AutoPark", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (OperationCanceledException)
            {
                LogWriter($"[{DateTime.Now:HH:mm:ss}] AutoPark cancelled\r\n");
            }
            catch (Exception ex)
            {
                // Qualunque interruzione va resa visibile: la montatura può essere rimasta
                // a metà strada.
                _MyTelescope.StopAnyMovement();
                LogWriter($"[{DateTime.Now:HH:mm:ss}] AutoPark FAILED: {ex.Message}\r\n");
                MessageBox.Show(this, ex.Message, "AutoPark failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                MoveButtonsActive = false;
                UpdateMovementButtons();
                await RefreshImage();
            }
        }

        private void LogWriter(string msg)
        {
            if (log == null || log.IsDisposed)
                return;
            log.Write(msg);
        }

        LogForm log;

        private void ShowLog()
        {
            if (log == null || log.IsDisposed)
                log = new LogForm();
            if (!log.Visible)
                log.Show(this);
        }

        private async void tbLum_ValueChanged(object sender, EventArgs e)
        {

            await _vpDriver.UpdateImageAndPosition();
        }

        private async void tbContrast_ValueChanged(object sender, EventArgs e)
        {

            await _vpDriver.UpdateImageAndPosition();
        }

        private void cmbImageToShow_SelectedIndexChanged(object sender, EventArgs e)
        {
            switch (cmbImageToShow.SelectedIndex)
            {
                case 0:
                    _ImageToShow = ImageToShow.LiveTracking;
                    break;
                case 1:
                    _ImageToShow = ImageToShow.LiveAllMarkers;
                    break;
                case 2:
                    _ImageToShow = ImageToShow.Reference1;
                    picCurrent.Image = config.ReferenceImage1;
                    break;
                case 3:
                    _ImageToShow = ImageToShow.Reference2;
                    picCurrent.Image = config.ReferenceImage2;
                    break;
            }
        }

        ImageToShow _ImageToShow;

        private enum ImageToShow
        {
            LiveTracking,
            LiveAllMarkers,
            Reference1,
            Reference2,
        }

        private void cmbReferenceImage_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (config == null)
                return;

            if (cmbReferenceImage.SelectedIndex == 0)
            {
                _markersFinder = new MarkerMatchEngine(config.ReferenceImage1);
            }
            else
            {
                _markersFinder = new MarkerMatchEngine(config.ReferenceImage2);
            }
            _vpDriver.ChangeVerifier(_markersFinder);
        }
    }

}
