//using Accord.Controls;
using ASCOM.DriverAccess;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using VisualMountParking.Camera;
using VisualMountParking.Markers;

namespace VisualMountParking
{
    public partial class SettingsForm : Form
    {
        public SettingsForm()
        {
            InitializeComponent();
            this.Icon = Properties.Resources._2bs_logo;
            Theme.ApplyColors(this, Theme.Current);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.ApplyDarkTitleBar(this, Theme.Current == AppThemeMode.Dark);
        }

        public Config Config { get; internal set; }

        private async void btPreview_Click(object sender, EventArgs e)
        {
            // L'attesa della camera può durare fino a ~20 s (RTSP): la finestra deve restare
            // reattiva, quindi niente attesa sincrona sul thread dell'interfaccia.
            btPreview.Enabled = false;
            btSetAsReference1.Enabled = false;
            btSetAsReference2.Enabled = false;
            UseWaitCursor = true;
            try
            {
                using (var camera = CameraFactory.Instance.GetCamera(Config.CameraName))
                {
                    camera.Initialize(Config.CameraSettings);

                    // Le immagini intermedie ("connessione in corso" con stato ed errori) vengono
                    // mostrate mentre si aspetta il primo fotogramma vero.
                    var progress = new Progress<Bitmap>(ShowPreviewImage);
                    // Task.Run: alcune camere fanno lavoro sincrono (apertura del dispositivo,
                    // lettura del file) prima del primo await.
                    var result = await Task.Run(() => LoadWithRetryAsync(camera, progress));
                    if (result.Image == null)
                        return;
                    ShowPreviewImage(result.Image);
                    if (IsDisposed)
                        return;
                    // Mai usare come riferimento un'immagine di stato o di errore
                    btSetAsReference1.Enabled = result.IsRealFrame;
                    btSetAsReference2.Enabled = result.IsRealFrame;
                    lbl_ImgSize.Text = result.IsRealFrame
                        ? $"size= {result.Image.Width} x {result.Image.Height}"
                        : "no image from the camera";
                }
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    MessageBox.Show(this, ex.Message, ex.GetType().Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!IsDisposed)
                {
                    UseWaitCursor = false;
                    btPreview.Enabled = true;
                }
            }
        }

        // Mostra un'immagine nell'anteprima e rilascia quella precedente. Se la finestra è già
        // stata chiusa (le immagini intermedie arrivano in modo asincrono) la scarta.
        private void ShowPreviewImage(Bitmap image)
        {
            if (IsDisposed)
            {
                image.Dispose();
                return;
            }
            var old = picPreview.Image;
            picPreview.Image = image;
            if (old != null && !ReferenceEquals(old, image))
                old.Dispose();
        }

        private struct PreviewResult
        {
            public Bitmap Image;
            public bool IsRealFrame;
        }

        // Alcune camere (es. RTSP) si connettono in background e restituiscono subito un
        // placeholder "in corso": qui aspettiamo un frame vero, altrimenti la Preview (che usa
        // una camera usa-e-getta) mostrerebbe sempre e solo il placeholder. I placeholder
        // vengono passati a progress, che ne diventa proprietario.
        private static async Task<PreviewResult> LoadWithRetryAsync(ICamera camera, IProgress<Bitmap> progress)
        {
            // ~20 secondi di attesa massima: una Reolink sullo stream main impiega già 4-5 s
            // solo per aprire la connessione RTSP.
            for (int i = 0; ; i++)
            {
                var img = await camera.LoadImageAsync();
                if (!(camera is RtspCamera rtsp) || rtsp.IsReady)
                    return new PreviewResult { Image = img, IsRealFrame = true };
                if (i >= 79)
                    // ultimo stato: resta visibile per capire perché non si è collegata
                    return new PreviewResult { Image = img, IsRealFrame = false };
                progress.Report(img);
                await Task.Delay(250);
            }
        }

        private void btSave_Click(object sender, EventArgs e)
        {
            CopyFormToConfig();

            //DialogResult = DialogResult.OK;
            Config.Save();
            //this.Close();
        }


        private void SettingsForm_Load(object sender, EventArgs e)
        {
            CopyConfigToForm();
        }

        private void CopyConfigToForm()
        {
            // Telescope
            txtTelescopeDriver.Text = Config.TelescopeDriver;

            numSlowRate.Value = ClampTo(numSlowRate, Config.SlowRate);
            numFastRate.Value = ClampTo(numFastRate, Config.FastRate);
            txtSlowCommand.Text = Config.SlowCommand ?? "";
            txtFastCommand.Text = Config.FastCommand ?? "";
            chkCommandRaw.Checked = Config.SpeedCommandRaw;

            cmbAutoParkSpeed.SelectedIndex = Config.AutoParkSpeed == MoveSpeed.Fast ? 1 : 0;
            numAutoParkRaTime.Value = ClampTo(numAutoParkRaTime, Config.AutoParkRaSeconds);
            numAutoParkDecTime.Value = ClampTo(numAutoParkDecTime, Config.AutoParkDecSeconds);

            // Image
            // dropdown items 
            cmbSourceType.Items.Clear();
            foreach (var item in CameraFactory.Instance.Names)
                cmbSourceType.Items.Add(item);
            // set current selection
            // (SelectedIndexChanged mostra in txtSource le impostazioni del tipo scelto)
            int i = CameraFactory.Instance.Names.IndexOf(Config.CameraName);
            _shownSourceType = null;
            cmbSourceType.SelectedIndex = Math.Max(i, 0);

            // AutoPark
            numMarkerIdAr.Value = Config.AutoParkAR.MarkerId;
            numMarkerIdDec.Value = Config.AutoParkDec.MarkerId;

            chkReverseAR.Checked = Config.AutoParkAR.ReverseDirection;
            chkReverseDec.Checked = Config.AutoParkDec.ReverseDirection;

            numPositionTolerance.Value = (decimal)Config.PositionTolerance;
            numRecognitionAttempts.Value = ClampTo(numRecognitionAttempts, Config.MarkerRecognitionAttempts);

            // Park check
            chkSiteCheck.Checked = Config.SiteLatitude.HasValue && Config.SiteLongitude.HasValue;
            numSiteLat.Value = ClampTo(numSiteLat, Config.SiteLatitude ?? 0);
            numSiteLon.Value = ClampTo(numSiteLon, Config.SiteLongitude ?? 0);
            numCoordTol.Value = ClampTo(numCoordTol, Config.CoordinatesTolerance);
            chkParkCheck.Checked = Config.ParkAltitude.HasValue && Config.ParkAzimuth.HasValue;
            numParkAlt.Value = ClampTo(numParkAlt, Config.ParkAltitude ?? 0);
            numParkAz.Value = ClampTo(numParkAz, Config.ParkAzimuth ?? 0);
            numParkTol.Value = ClampTo(numParkTol, Config.ParkPositionTolerance);
            UpdateParkCheckControls();

        }
        private void CopyFormToConfig()
        {
            Config.SlowRate = (double)numSlowRate.Value;
            Config.FastRate = (double)numFastRate.Value;
            Config.SlowCommand = txtSlowCommand.Text.Trim();
            Config.FastCommand = txtFastCommand.Text.Trim();
            Config.SpeedCommandRaw = chkCommandRaw.Checked;
            Config.AutoParkSpeed = cmbAutoParkSpeed.SelectedIndex == 1 ? MoveSpeed.Fast : MoveSpeed.Slow;
            Config.AutoParkRaSeconds = (double)numAutoParkRaTime.Value;
            Config.AutoParkDecSeconds = (double)numAutoParkDecTime.Value;

            // AutoPark			
            Config.AutoParkAR.MarkerId = (int)numMarkerIdAr.Value;
            Config.AutoParkDec.MarkerId = (int)numMarkerIdDec.Value;
            Config.AutoParkAR.ReverseDirection = chkReverseAR.Checked;
            Config.AutoParkDec.ReverseDirection = chkReverseDec.Checked;
            Config.PositionTolerance = (double)numPositionTolerance.Value;
            Config.MarkerRecognitionAttempts = (int)numRecognitionAttempts.Value;

            // Park check: valori null = controllo disattivato
            Config.SiteLatitude = chkSiteCheck.Checked ? (double?)numSiteLat.Value : null;
            Config.SiteLongitude = chkSiteCheck.Checked ? (double?)numSiteLon.Value : null;
            Config.CoordinatesTolerance = (double)numCoordTol.Value;
            Config.ParkAltitude = chkParkCheck.Checked ? (double?)numParkAlt.Value : null;
            Config.ParkAzimuth = chkParkCheck.Checked ? (double?)numParkAz.Value : null;
            Config.ParkPositionTolerance = (double)numParkTol.Value;
        }

        private static decimal ClampTo(NumericUpDown num, double value)
        {
            var v = (decimal)value;
            return Math.Max(num.Minimum, Math.Min(num.Maximum, v));
        }

        /// <summary>
        /// Montatura già connessa nella finestra principale, usata da "Read from mount"
        /// (null o non connessa = pulsante disattivato).
        /// </summary>
        internal MyTelescope MainTelescope { get; set; }

        private void ParkCheckEnabled_CheckedChanged(object sender, EventArgs e)
        {
            UpdateParkCheckControls();
        }

        private void UpdateParkCheckControls()
        {
            numSiteLat.Enabled = numSiteLon.Enabled = numCoordTol.Enabled = chkSiteCheck.Checked;
            numParkAlt.Enabled = numParkAz.Enabled = numParkTol.Enabled = chkParkCheck.Checked;
            var connected = MainTelescope != null && MainTelescope.IsTelescopeConnected;
            btReadPark.Enabled = chkParkCheck.Checked && connected;
            btReadSite.Enabled = chkSiteCheck.Checked && connected;
            btTestSlow.Enabled = connected && txtSlowCommand.Text.Trim().Length > 0;
            btTestFast.Enabled = connected && txtFastCommand.Text.Trim().Length > 0;
        }

        private void SpeedCommand_TextChanged(object sender, EventArgs e)
        {
            UpdateParkCheckControls();
        }

        private void btTestSlow_Click(object sender, EventArgs e) => TestSpeedCommand(txtSlowCommand.Text);

        private void btTestFast_Click(object sender, EventArgs e) => TestSpeedCommand(txtFastCommand.Text);

        // Invia il comando della velocità senza muovere la montatura
        private void TestSpeedCommand(string command)
        {
            try
            {
                MainTelescope.SendCommandBlind(command.Trim(), chkCommandRaw.Checked);
                MessageBox.Show(this, $"Command \"{command.Trim()}\" sent to the mount.", "Mount command",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Mount command failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btReadSite_Click(object sender, EventArgs e)
        {
            var site = MainTelescope?.GetSiteTime();
            if (site == null || !site.SiteLatitude.HasValue || !site.SiteLongitude.HasValue)
            {
                MessageBox.Show(this, "Site not available: connect the mount in the main window.", "Read from mount",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var msg = $"The mount's CURRENT site is Lat {site.SiteLatitude.Value:0.000000}° / Lon {site.SiteLongitude.Value:0.000000}°.\r\nUse it as reference site?\r\n\r\n" +
                      "The check compares the mount with these values: copy them only if you know the mount's site is correct, " +
                      "otherwise enter the observatory coordinates by hand.";
            if (MessageBox.Show(this, msg, "Read from mount", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            numSiteLat.Value = ClampTo(numSiteLat, site.SiteLatitude.Value);
            numSiteLon.Value = ClampTo(numSiteLon, site.SiteLongitude.Value);
        }

        private void btReadPark_Click(object sender, EventArgs e)
        {
            var pos = MainTelescope?.GetPosition();
            if (pos == null || !pos.Altitude.HasValue || !pos.Azimuth.HasValue)
            {
                MessageBox.Show(this, "Position not available: connect the mount in the main window.", "Read from mount",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var msg = $"The mount's CURRENT position is Alt {pos.Altitude.Value:0.00}° / Az {pos.Azimuth.Value:0.00}°.\r\nUse it as park position?\r\n\r\n" +
                      "Do it only if the mount is physically at park and its time and site are correct.";
            if (pos.AtPark == true)
                msg += "\r\n\r\nWARNING: the mount reports At Park; some mounts do not update their coordinates while parked: unpark it first.";
            if (MessageBox.Show(this, msg, "Read from mount", MessageBoxButtons.YesNo,
                    pos.AtPark == true ? MessageBoxIcon.Warning : MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            numParkAlt.Value = ClampTo(numParkAlt, pos.Altitude.Value);
            numParkAz.Value = ClampTo(numParkAz, pos.Azimuth.Value);
        }

        private void txtSource_Validated(object sender, EventArgs e)
        {
            Config.CameraSettings = txtSource.Text;
            Config.SetCameraSettingsFor(Config.CameraName, txtSource.Text);
        }

        // Tipo di camera di cui txtSource mostra ora le impostazioni (null finché il form
        // non è stato caricato)
        private string _shownSourceType;

        private void cmbSourceType_SelectedIndexChanged(object sender, EventArgs e)
        {
            var newType = (string)cmbSourceType.SelectedItem;
            // null: Items.Clear() durante il caricamento del form, nessun tipo selezionato
            if (newType == null || newType == _shownSourceType)
                return;

            // Si ricorda quanto scritto per il tipo precedente e si mostra l'ultimo valore
            // inserito per il nuovo tipo
            if (_shownSourceType != null)
                Config.SetCameraSettingsFor(_shownSourceType, txtSource.Text);
            _shownSourceType = newType;

            Config.CameraName = newType;
            Config.CameraSettings = Config.GetCameraSettingsFor(newType);
            txtSource.Text = Config.CameraSettings;
            //switch (Config.SourceType)
            //{
            //    case ImageSourceType.File:
            //        lblSource.Text = "Path:";
            //        txtSource.AutoCompleteSource = AutoCompleteSource.FileSystem;
            //        break;
            //    case ImageSourceType.URL:
            //        lblSource.Text = "URL:";
            //        txtSource.AutoCompleteSource = AutoCompleteSource.HistoryList;
            //        break;
            //}
        }

        private void btLightOn_Click(object sender, EventArgs e)
        {
            using (var form = new EditCommand())
            {

                form.Command = Config.LightOnCommand;
                if (form.ShowDialog() == DialogResult.OK)
                {
                    Config.LightOnCommand = form.Command;
                }
            }
        }

        private void btLightOff_Click(object sender, EventArgs e)
        {
            using (var form = new EditCommand())
            {

                form.Command = Config.LightOffCommand;
                if (form.ShowDialog() == DialogResult.OK)
                {
                    Config.LightOffCommand = form.Command;
                }
            }
        }

        private void btExportPreview_Click(object sender, EventArgs e)
        {
            using (var dlg = new SaveFileDialog())
            {
                dlg.Filter = "png file (*.png)|*.png";
                dlg.FileName = "PreviewImage.png";
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    picPreview.Image.Save(dlg.FileName);
                }
            }
        }

        private void btTelescopeChoose_Click(object sender, EventArgs e)
        {
            var progId = Telescope.Choose(Config.TelescopeDriver);
            if (string.IsNullOrEmpty(progId))
                return;
            txtTelescopeDriver.Text = progId;
            Config.TelescopeDriver = progId;
        }

        private void SettingsForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            //StoreMoveSettings();
        }

        private void btSetAsReference_Click(object sender, EventArgs e)
        {
            Config.ReferenceImage1 = new Bitmap(picPreview.Image);
        }

        private void btApply_Click(object sender, EventArgs e)
        {
            CopyFormToConfig();
        }

        private void btSetAsReference2_Click(object sender, EventArgs e)
        {
            Config.ReferenceImage2 = new Bitmap(picPreview.Image);
        }

        private void btSaveMarkers_Click(object sender, EventArgs e)
        {
            using (var saveFileDialog1 = new SaveFileDialog())
            {
                saveFileDialog1.FileName = "ArUco_Markers.png";
                saveFileDialog1.Filter = "png files (*.png)|*.png";
                saveFileDialog1.RestoreDirectory = true;
                if (saveFileDialog1.ShowDialog() == DialogResult.OK)
                {
                    ArucoUtilities.PrintArucoBoard(saveFileDialog1.FileName);
                }
            }
        }

        private void btShowSpeed_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtTelescopeDriver.Text))
            {
                txtAllowedRates.Text = "Please select a mount driver";
                return;
            }
            // Con la montatura già connessa nella finestra principale usa quella connessione
            if (MainTelescope != null && MainTelescope.IsTelescopeConnected
                && string.Equals(MainTelescope.DriverName, txtTelescopeDriver.Text, StringComparison.OrdinalIgnoreCase))
            {
                txtAllowedRates.Text = MainTelescope.GetRatesTxt();
                return;
            }
            var t = new MyTelescope();
            t.Initialize(txtTelescopeDriver.Text);
            t.Connect();
            try
            {
                txtAllowedRates.Text = t.GetRatesTxt();
            }
            finally
            {
                t.Disconnect();
            }
        }

        private void btCancel_Click(object sender, EventArgs e)
        {

        }
    }
}
