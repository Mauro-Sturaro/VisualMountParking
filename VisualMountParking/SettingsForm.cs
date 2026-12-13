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

        private void btPreview_Click(object sender, EventArgs e)
        {
            try
            {
                using (var camera = CameraFactory.Instance.GetCamera(Config.CameraName))
                {
                    camera.Initialize(Config.CameraSettings);

                    var img = AsyncUtil.RunSync(() => LoadWithRetryAsync(camera));
                    if (img != null)
                    {
                        picPreview.Image = img;
                        btSetAsReference1.Enabled = true;
                        btSetAsReference2.Enabled = true;
                        lbl_ImgSize.Text = $"size= {img.Width} x {img.Height}";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, ex.GetType().Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

        }

        // Alcune camere (es. RTSP) si connettono in background e restituiscono subito un
        // placeholder "in corso": qui aspettiamo un frame vero, altrimenti la Preview (che usa
        // una camera usa-e-getta) mostrerebbe sempre e solo il placeholder.
        private static async Task<Bitmap> LoadWithRetryAsync(ICamera camera)
        {
            Bitmap img = null;
            for (int i = 0; i < 40; i++) // ~10 secondi di attesa massima
            {
                img?.Dispose();
                img = await camera.LoadImageAsync();
                if (!(camera is RtspCamera rtsp) || rtsp.IsReady)
                    break;
                await Task.Delay(250);
            }
            return img;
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

            numRaRrate.Value = (decimal)Config.MoveRaRate;
            numDecRate.Value = (decimal)Config.MoveDecRate;

            numRaTime.Value = (decimal)Config.MoveRaTime;
            numDecTime.Value = (decimal)Config.MoveDecTime;

            numFastSpeed.Value = (decimal)Config.FastRateMultiplier;
            numFastTime.Value = (decimal)Config.FastTimeMultiplier;

            // Image
            // dropdown items 
            cmbSourceType.Items.Clear();
            foreach (var item in CameraFactory.Instance.Names)
                cmbSourceType.Items.Add(item);
            // set current selection
            int i = CameraFactory.Instance.Names.IndexOf(Config.CameraName);
            cmbSourceType.SelectedIndex = Math.Max(i, 0);

            txtSource.Text = Config.CameraSettings;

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
            Config.MoveRaRate = (double)numRaRrate.Value;
            Config.MoveDecRate = (double)numDecRate.Value;
            Config.MoveRaTime = (double)numRaTime.Value;
            Config.MoveDecTime = (double)numDecTime.Value;
            Config.FastRateMultiplier = (double)numFastSpeed.Value;
            Config.FastTimeMultiplier = (double)numFastTime.Value;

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
        }

        private void cmbSourceType_SelectedIndexChanged(object sender, EventArgs e)
        {

            Config.CameraName = (string)cmbSourceType.SelectedItem;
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
            var t = new MyTelescope();
            t.Initialize(txtTelescopeDriver.Text);
            t.Connect();
            txtAllowedRates.Text = t.GetRatesTxt();
        }

        private void btCancel_Click(object sender, EventArgs e)
        {

        }
    }
}
