using System;
using System.Drawing;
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
            InitializeMountControl();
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

        // Immagine live mostrata in picCurrent, creata qui e quindi da rilasciare quando viene
        // sostituita. Le immagini di riferimento appartengono a config e non vanno rilasciate.
        private Image _liveImage;

        private void _vpDriver_ImageChanged(object sender, ImageChangedEventArgs e)
        {
            // La copia è necessaria: e.NewImage resta dell'AutoPark, che la analizza su un altro
            // thread e la rilascia all'acquisizione successiva. Mostrarla direttamente farebbe
            // fallire il ridisegno ("Object is currently in use elsewhere" o, dopo il rilascio,
            // "Parameter is not valid").
            if (_ImageToShow == ImageToShow.LiveTracking)
            {
                ShowLiveImage((Image)e.NewImage.Clone());
            }
            else if (_ImageToShow == ImageToShow.LiveAllMarkers)
            {
                // ShowAllMarkers rilascia la copia ricevuta e restituisce un'immagine nuova
                var copy = (Bitmap)e.NewImage.Clone();
                ShowLiveImage(_markersFinder.ShowAllMarkers(copy));
            }
        }

        private void ShowLiveImage(Image image)
        {
            var previous = _liveImage;
            picCurrent.Image = image;
            _liveImage = image;
            previous?.Dispose();
        }

        private void ShowReferenceImage(Image image)
        {
            picCurrent.Image = image;
            // l'immagine live non è più mostrata: va rilasciata ora
            _liveImage?.Dispose();
            _liveImage = null;
        }

        private async Task RefreshImage()
        {
            await _vpDriver.UpdateImageAndPosition();
            picCurrent.Invalidate();
        }

        // Il bordo segue ogni analisi dell'immagine, comprese quelle fatte dall'AutoPark.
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

        private void picCurrent_Paint(object sender, PaintEventArgs e)
        {
            if (picCurrent.Image == null)
                return;

            // L'overlay segue la vista scelta in "Show": solo in Live tracking, anche mentre si
            // tiene premuto sull'immagine per vedere il riferimento (confronto con le croci).
            // Sulle immagini di riferimento scelte in "Show" non ha senso, e All markers ha già
            // i suoi contorni.
            if (cmbImageToShow.SelectedIndex != 0)
                return;

            OverlayRenderer.Draw((PictureBox)sender, e.Graphics, _vpDriver.GetZoneMatch(), ShowingOriginal);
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

                    // La montatura si disconnette solo se è cambiato il driver, non per modifiche
                    // che non la riguardano.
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
                ShowReferenceImage(config.ReferenceImage1);
            }
            else
            {
                _ImageToShow = ImageToShow.Reference2;
                ShowReferenceImage(config.ReferenceImage2);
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
                    ShowReferenceImage(config.ReferenceImage1);
                    break;
                case 3:
                    _ImageToShow = ImageToShow.Reference2;
                    ShowReferenceImage(config.ReferenceImage2);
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
