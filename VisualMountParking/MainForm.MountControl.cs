using ASCOM.DeviceInterface;
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace VisualMountParking
{
    // Controllo manuale della montatura: connessione, park, frecce (a pressione e a durata),
    // STOP e stato dei pulsanti.
    public partial class MainForm
    {
        private void InitializeMountControl()
        {
            numMoveSeconds.Value = Math.Max(numMoveSeconds.Minimum, Math.Min(numMoveSeconds.Maximum, (decimal)config.ManualMoveSeconds));
            _holdWatchdog.Tick += HoldWatchdog_Tick;
            foreach (var b in new Control[] { btRaLow, btRaHigh, btDecLow, btDecHigh })
                _controlToolTip.SetToolTip(b, $"Moves while the button is held down (max {MaxHoldTime.TotalSeconds:0} s)");
            foreach (var b in new Control[] { btRaLow2, btRaHigh2, btDecLow2, btDecHigh2 })
                _controlToolTip.SetToolTip(b, "Moves for the time set below");
            _controlToolTip.SetToolTip(numMoveSeconds, "Duration of the double-arrow moves (seconds)");
            _controlToolTip.SetToolTip(chkFast, "Use the Fast speed instead of the Slow one (Settings > Telescope)");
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
    }
}
