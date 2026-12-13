namespace VisualMountParking
{
    partial class MainForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
            this.picCurrent = new System.Windows.Forms.PictureBox();
            this.pnlImageBorder = new System.Windows.Forms.Panel();
            this.pnlToolbar = new System.Windows.Forms.Panel();
            this.btThemeToggle = new System.Windows.Forms.Button();
            this.chkImageSize = new System.Windows.Forms.CheckBox();
            this.cmbReferenceImage = new System.Windows.Forms.ComboBox();
            this.label4 = new System.Windows.Forms.Label();
            this.cmbImageToShow = new System.Windows.Forms.ComboBox();
            this.label3 = new System.Windows.Forms.Label();
            this.pnlSidebar = new System.Windows.Forms.FlowLayoutPanel();
            this.lblMoveTime = new System.Windows.Forms.Label();
            this.numMoveSeconds = new System.Windows.Forms.NumericUpDown();
            this.chkFast = new System.Windows.Forms.CheckBox();
            this.pnlCardConnection = new System.Windows.Forms.Panel();
            this.lblConnectionStatus = new System.Windows.Forms.Label();
            this.btConnect = new VisualMountParking.ThemedButton();
            this.lblCardConnection = new System.Windows.Forms.Label();
            this.pnlCardPosition = new System.Windows.Forms.Panel();
            this.lblCardPosition = new System.Windows.Forms.Label();
            this.lblRaCaption = new System.Windows.Forms.Label();
            this.lblRaValue = new System.Windows.Forms.Label();
            this.lblDecCaption = new System.Windows.Forms.Label();
            this.lblDecValue = new System.Windows.Forms.Label();
            this.lblAltCaption = new System.Windows.Forms.Label();
            this.lblAltValue = new System.Windows.Forms.Label();
            this.lblAzCaption = new System.Windows.Forms.Label();
            this.lblAzValue = new System.Windows.Forms.Label();
            this.lblPierCaption = new System.Windows.Forms.Label();
            this.lblPierValue = new System.Windows.Forms.Label();
            this.pnlCardMount = new System.Windows.Forms.Panel();
            this.btDecHigh2 = new VisualMountParking.ThemedButton();
            this.btDecHigh = new VisualMountParking.ThemedButton();
            this.btDecLow = new VisualMountParking.ThemedButton();
            this.btDecLow2 = new VisualMountParking.ThemedButton();
            this.label2 = new System.Windows.Forms.Label();
            this.btRaHigh2 = new VisualMountParking.ThemedButton();
            this.btRaHigh = new VisualMountParking.ThemedButton();
            this.btRaLow = new VisualMountParking.ThemedButton();
            this.btRaLow2 = new VisualMountParking.ThemedButton();
            this.label1 = new System.Windows.Forms.Label();
            this.lblCardMount = new System.Windows.Forms.Label();
            this.pnlCardActions = new System.Windows.Forms.Panel();
            this.btSTOP = new VisualMountParking.ThemedButton();
            this.btAutoPark = new VisualMountParking.ThemedButton();
            this.btPark = new VisualMountParking.ThemedButton();
            this.lblCardActions = new System.Windows.Forms.Label();
            this.pnlCardAccessories = new System.Windows.Forms.Panel();
            this.btLightOFF = new VisualMountParking.ThemedButton();
            this.btLightON = new VisualMountParking.ThemedButton();
            this.lblCardAccessories = new System.Windows.Forms.Label();
            this.btSettings = new VisualMountParking.ThemedButton();
            this.timerImage = new System.Windows.Forms.Timer(this.components);
            this.timerMountStat = new System.Windows.Forms.Timer(this.components);
            ((System.ComponentModel.ISupportInitialize)(this.picCurrent)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numMoveSeconds)).BeginInit();
            this.pnlImageBorder.SuspendLayout();
            this.pnlToolbar.SuspendLayout();
            this.pnlSidebar.SuspendLayout();
            this.pnlCardConnection.SuspendLayout();
            this.pnlCardPosition.SuspendLayout();
            this.pnlCardMount.SuspendLayout();
            this.pnlCardActions.SuspendLayout();
            this.pnlCardAccessories.SuspendLayout();
            this.SuspendLayout();
            // 
            // picCurrent
            // 
            this.picCurrent.Dock = System.Windows.Forms.DockStyle.Fill;
            this.picCurrent.Location = new System.Drawing.Point(10, 10);
            this.picCurrent.Name = "picCurrent";
            this.picCurrent.Size = new System.Drawing.Size(616, 594);
            this.picCurrent.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.picCurrent.TabIndex = 7;
            this.picCurrent.TabStop = false;
            this.picCurrent.Paint += new System.Windows.Forms.PaintEventHandler(this.picCurrent_Paint);
            this.picCurrent.MouseDown += new System.Windows.Forms.MouseEventHandler(this.picCurrent_MouseDown);
            this.picCurrent.MouseUp += new System.Windows.Forms.MouseEventHandler(this.picCurrent_MouseUp);
            // 
            // pnlImageBorder
            // 
            this.pnlImageBorder.Controls.Add(this.picCurrent);
            this.pnlImageBorder.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlImageBorder.Location = new System.Drawing.Point(0, 44);
            this.pnlImageBorder.Name = "pnlImageBorder";
            this.pnlImageBorder.Padding = new System.Windows.Forms.Padding(10);
            this.pnlImageBorder.Size = new System.Drawing.Size(636, 614);
            this.pnlImageBorder.TabIndex = 55;
            // 
            // pnlToolbar
            // 
            this.pnlToolbar.Controls.Add(this.btThemeToggle);
            this.pnlToolbar.Controls.Add(this.chkImageSize);
            this.pnlToolbar.Controls.Add(this.cmbReferenceImage);
            this.pnlToolbar.Controls.Add(this.label4);
            this.pnlToolbar.Controls.Add(this.cmbImageToShow);
            this.pnlToolbar.Controls.Add(this.label3);
            this.pnlToolbar.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlToolbar.Location = new System.Drawing.Point(0, 0);
            this.pnlToolbar.Name = "pnlToolbar";
            this.pnlToolbar.Size = new System.Drawing.Size(876, 44);
            this.pnlToolbar.TabIndex = 60;
            this.pnlToolbar.Tag = "toolbar";
            // 
            // btThemeToggle
            // 
            this.btThemeToggle.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btThemeToggle.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btThemeToggle.Location = new System.Drawing.Point(834, 6);
            this.btThemeToggle.Name = "btThemeToggle";
            this.btThemeToggle.Size = new System.Drawing.Size(32, 32);
            this.btThemeToggle.TabIndex = 20;
            this.btThemeToggle.Tag = "icon";
            this.btThemeToggle.UseVisualStyleBackColor = true;
            this.btThemeToggle.Click += new System.EventHandler(this.btThemeToggle_Click);
            // 
            // chkImageSize
            // 
            this.chkImageSize.Appearance = System.Windows.Forms.Appearance.Button;
            this.chkImageSize.Checked = true;
            this.chkImageSize.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkImageSize.Location = new System.Drawing.Point(444, 6);
            this.chkImageSize.Name = "chkImageSize";
            this.chkImageSize.Size = new System.Drawing.Size(32, 32);
            this.chkImageSize.TabIndex = 6;
            this.chkImageSize.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.chkImageSize.UseVisualStyleBackColor = true;
            this.chkImageSize.CheckedChanged += new System.EventHandler(this.chkImageSize_CheckedChanged);
            // 
            // cmbReferenceImage
            // 
            this.cmbReferenceImage.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbReferenceImage.FormattingEnabled = true;
            this.cmbReferenceImage.Items.AddRange(new object[] {
            "Reference1",
            "Reference2"});
            this.cmbReferenceImage.Location = new System.Drawing.Point(280, 11);
            this.cmbReferenceImage.Name = "cmbReferenceImage";
            this.cmbReferenceImage.Size = new System.Drawing.Size(150, 21);
            this.cmbReferenceImage.TabIndex = 5;
            this.cmbReferenceImage.SelectedIndexChanged += new System.EventHandler(this.cmbReferenceImage_SelectedIndexChanged);
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Location = new System.Drawing.Point(220, 14);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(60, 13);
            this.label4.TabIndex = 54;
            this.label4.Text = "Reference:";
            // 
            // cmbImageToShow
            // 
            this.cmbImageToShow.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbImageToShow.FormattingEnabled = true;
            this.cmbImageToShow.Items.AddRange(new object[] {
            "Live tracking",
            "Live all markers",
            "Reference1",
            "Reference2"});
            this.cmbImageToShow.Location = new System.Drawing.Point(60, 11);
            this.cmbImageToShow.Name = "cmbImageToShow";
            this.cmbImageToShow.Size = new System.Drawing.Size(150, 21);
            this.cmbImageToShow.TabIndex = 4;
            this.cmbImageToShow.SelectedIndexChanged += new System.EventHandler(this.cmbImageToShow_SelectedIndexChanged);
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(10, 14);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(37, 13);
            this.label3.TabIndex = 52;
            this.label3.Text = "Show:";
            // 
            // pnlSidebar
            // 
            this.pnlSidebar.AutoScroll = true;
            this.pnlSidebar.Controls.Add(this.pnlCardConnection);
            this.pnlSidebar.Controls.Add(this.pnlCardPosition);
            this.pnlSidebar.Controls.Add(this.pnlCardMount);
            this.pnlSidebar.Controls.Add(this.pnlCardActions);
            this.pnlSidebar.Controls.Add(this.pnlCardAccessories);
            this.pnlSidebar.Controls.Add(this.btSettings);
            this.pnlSidebar.Dock = System.Windows.Forms.DockStyle.Right;
            this.pnlSidebar.FlowDirection = System.Windows.Forms.FlowDirection.TopDown;
            this.pnlSidebar.Location = new System.Drawing.Point(636, 44);
            this.pnlSidebar.Name = "pnlSidebar";
            this.pnlSidebar.Padding = new System.Windows.Forms.Padding(10);
            this.pnlSidebar.Size = new System.Drawing.Size(240, 614);
            this.pnlSidebar.TabIndex = 56;
            this.pnlSidebar.Tag = "sidebar";
            this.pnlSidebar.WrapContents = false;
            // 
            // pnlCardConnection
            // 
            this.pnlCardConnection.Controls.Add(this.lblConnectionStatus);
            this.pnlCardConnection.Controls.Add(this.btConnect);
            this.pnlCardConnection.Controls.Add(this.lblCardConnection);
            this.pnlCardConnection.Location = new System.Drawing.Point(10, 10);
            this.pnlCardConnection.Margin = new System.Windows.Forms.Padding(0, 0, 0, 10);
            this.pnlCardConnection.Name = "pnlCardConnection";
            this.pnlCardConnection.Size = new System.Drawing.Size(210, 68);
            this.pnlCardConnection.TabIndex = 0;
            this.pnlCardConnection.Tag = "card";
            // 
            // lblConnectionStatus
            // 
            this.lblConnectionStatus.AutoSize = true;
            this.lblConnectionStatus.Location = new System.Drawing.Point(56, 10);
            this.lblConnectionStatus.Name = "lblConnectionStatus";
            this.lblConnectionStatus.Size = new System.Drawing.Size(73, 13);
            this.lblConnectionStatus.TabIndex = 2;
            this.lblConnectionStatus.Text = "Disconnected";
            // 
            // btConnect
            // 
            this.btConnect.Location = new System.Drawing.Point(10, 30);
            this.btConnect.Name = "btConnect";
            this.btConnect.Size = new System.Drawing.Size(190, 28);
            this.btConnect.TabIndex = 1;
            this.btConnect.Tag = "accent";
            this.btConnect.Text = "Connect";
            this.btConnect.UseVisualStyleBackColor = true;
            this.btConnect.Click += new System.EventHandler(this.btConnect_Click);
            // 
            // lblCardConnection
            // 
            this.lblCardConnection.AutoSize = true;
            this.lblCardConnection.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblCardConnection.Location = new System.Drawing.Point(10, 8);
            this.lblCardConnection.Name = "lblCardConnection";
            this.lblCardConnection.Size = new System.Drawing.Size(70, 15);
            this.lblCardConnection.TabIndex = 0;
            this.lblCardConnection.Text = "Mount";
            // 
            // pnlCardPosition
            // 
            this.pnlCardPosition.Controls.Add(this.lblPierValue);
            this.pnlCardPosition.Controls.Add(this.lblPierCaption);
            this.pnlCardPosition.Controls.Add(this.lblAzValue);
            this.pnlCardPosition.Controls.Add(this.lblAzCaption);
            this.pnlCardPosition.Controls.Add(this.lblAltValue);
            this.pnlCardPosition.Controls.Add(this.lblAltCaption);
            this.pnlCardPosition.Controls.Add(this.lblDecValue);
            this.pnlCardPosition.Controls.Add(this.lblDecCaption);
            this.pnlCardPosition.Controls.Add(this.lblRaValue);
            this.pnlCardPosition.Controls.Add(this.lblRaCaption);
            this.pnlCardPosition.Controls.Add(this.lblCardPosition);
            this.pnlCardPosition.Location = new System.Drawing.Point(10, 88);
            this.pnlCardPosition.Margin = new System.Windows.Forms.Padding(0, 0, 0, 10);
            this.pnlCardPosition.Name = "pnlCardPosition";
            this.pnlCardPosition.Size = new System.Drawing.Size(210, 94);
            this.pnlCardPosition.TabIndex = 1;
            this.pnlCardPosition.Tag = "card";
            // 
            // lblCardPosition
            // 
            this.lblCardPosition.AutoSize = true;
            this.lblCardPosition.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblCardPosition.Location = new System.Drawing.Point(10, 8);
            this.lblCardPosition.Name = "lblCardPosition";
            this.lblCardPosition.Size = new System.Drawing.Size(130, 15);
            this.lblCardPosition.TabIndex = 0;
            this.lblCardPosition.Text = "Mount Position";
            // 
            // lblRaCaption
            // 
            this.lblRaCaption.AutoSize = true;
            this.lblRaCaption.Location = new System.Drawing.Point(10, 32);
            this.lblRaCaption.Name = "lblRaCaption";
            this.lblRaCaption.Size = new System.Drawing.Size(30, 13);
            this.lblRaCaption.TabIndex = 1;
            this.lblRaCaption.Text = "R.A.:";
            // 
            // lblRaValue
            // 
            this.lblRaValue.AutoSize = true;
            this.lblRaValue.Location = new System.Drawing.Point(40, 32);
            this.lblRaValue.Name = "lblRaValue";
            this.lblRaValue.Size = new System.Drawing.Size(30, 13);
            this.lblRaValue.TabIndex = 2;
            this.lblRaValue.Text = "\u2014";
            // 
            // lblDecCaption
            // 
            this.lblDecCaption.AutoSize = true;
            this.lblDecCaption.Location = new System.Drawing.Point(112, 32);
            this.lblDecCaption.Name = "lblDecCaption";
            this.lblDecCaption.Size = new System.Drawing.Size(30, 13);
            this.lblDecCaption.TabIndex = 3;
            this.lblDecCaption.Text = "Dec.:";
            // 
            // lblDecValue
            // 
            this.lblDecValue.AutoSize = true;
            this.lblDecValue.Location = new System.Drawing.Point(144, 32);
            this.lblDecValue.Name = "lblDecValue";
            this.lblDecValue.Size = new System.Drawing.Size(30, 13);
            this.lblDecValue.TabIndex = 4;
            this.lblDecValue.Text = "\u2014";
            // 
            // lblAltCaption
            // 
            this.lblAltCaption.AutoSize = true;
            this.lblAltCaption.Location = new System.Drawing.Point(10, 52);
            this.lblAltCaption.Name = "lblAltCaption";
            this.lblAltCaption.Size = new System.Drawing.Size(30, 13);
            this.lblAltCaption.TabIndex = 5;
            this.lblAltCaption.Text = "Alt:";
            // 
            // lblAltValue
            // 
            this.lblAltValue.AutoSize = true;
            this.lblAltValue.Location = new System.Drawing.Point(40, 52);
            this.lblAltValue.Name = "lblAltValue";
            this.lblAltValue.Size = new System.Drawing.Size(30, 13);
            this.lblAltValue.TabIndex = 6;
            this.lblAltValue.Text = "\u2014";
            // 
            // lblAzCaption
            // 
            this.lblAzCaption.AutoSize = true;
            this.lblAzCaption.Location = new System.Drawing.Point(112, 52);
            this.lblAzCaption.Name = "lblAzCaption";
            this.lblAzCaption.Size = new System.Drawing.Size(30, 13);
            this.lblAzCaption.TabIndex = 7;
            this.lblAzCaption.Text = "Az:";
            // 
            // lblAzValue
            // 
            this.lblAzValue.AutoSize = true;
            this.lblAzValue.Location = new System.Drawing.Point(144, 52);
            this.lblAzValue.Name = "lblAzValue";
            this.lblAzValue.Size = new System.Drawing.Size(30, 13);
            this.lblAzValue.TabIndex = 8;
            this.lblAzValue.Text = "\u2014";
            // 
            // lblPierCaption
            // 
            this.lblPierCaption.AutoSize = true;
            this.lblPierCaption.Location = new System.Drawing.Point(10, 72);
            this.lblPierCaption.Name = "lblPierCaption";
            this.lblPierCaption.Size = new System.Drawing.Size(30, 13);
            this.lblPierCaption.TabIndex = 9;
            this.lblPierCaption.Text = "Pier side:";
            // 
            // lblPierValue
            // 
            this.lblPierValue.AutoSize = true;
            this.lblPierValue.Location = new System.Drawing.Point(70, 72);
            this.lblPierValue.Name = "lblPierValue";
            this.lblPierValue.Size = new System.Drawing.Size(30, 13);
            this.lblPierValue.TabIndex = 10;
            this.lblPierValue.Text = "\u2014";
            // 
            // pnlCardMount
            // 
            this.pnlCardMount.Controls.Add(this.chkFast);
            this.pnlCardMount.Controls.Add(this.numMoveSeconds);
            this.pnlCardMount.Controls.Add(this.lblMoveTime);
            this.pnlCardMount.Controls.Add(this.btDecHigh2);
            this.pnlCardMount.Controls.Add(this.btDecHigh);
            this.pnlCardMount.Controls.Add(this.btDecLow);
            this.pnlCardMount.Controls.Add(this.btDecLow2);
            this.pnlCardMount.Controls.Add(this.label2);
            this.pnlCardMount.Controls.Add(this.btRaHigh2);
            this.pnlCardMount.Controls.Add(this.btRaHigh);
            this.pnlCardMount.Controls.Add(this.btRaLow);
            this.pnlCardMount.Controls.Add(this.btRaLow2);
            this.pnlCardMount.Controls.Add(this.label1);
            this.pnlCardMount.Controls.Add(this.lblCardMount);
            this.pnlCardMount.Location = new System.Drawing.Point(10, 192);
            this.pnlCardMount.Margin = new System.Windows.Forms.Padding(0, 0, 0, 10);
            this.pnlCardMount.Name = "pnlCardMount";
            this.pnlCardMount.Size = new System.Drawing.Size(210, 144);
            this.pnlCardMount.TabIndex = 2;
            this.pnlCardMount.Tag = "card";
            // 
            // lblMoveTime
            // 
            this.lblMoveTime.AutoSize = true;
            this.lblMoveTime.Location = new System.Drawing.Point(10, 104);
            this.lblMoveTime.Name = "lblMoveTime";
            this.lblMoveTime.Size = new System.Drawing.Size(30, 13);
            this.lblMoveTime.TabIndex = 34;
            this.lblMoveTime.Text = ">> (s):";
            // 
            // numMoveSeconds
            // 
            this.numMoveSeconds.DecimalPlaces = 1;
            this.numMoveSeconds.Increment = new decimal(new int[] {
            5,
            0,
            0,
            65536});
            this.numMoveSeconds.Location = new System.Drawing.Point(50, 101);
            this.numMoveSeconds.Maximum = new decimal(new int[] {
            60,
            0,
            0,
            0});
            this.numMoveSeconds.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            65536});
            this.numMoveSeconds.Name = "numMoveSeconds";
            this.numMoveSeconds.Size = new System.Drawing.Size(70, 20);
            this.numMoveSeconds.TabIndex = 15;
            this.numMoveSeconds.Value = new decimal(new int[] {
            3,
            0,
            0,
            0});
            this.numMoveSeconds.ValueChanged += new System.EventHandler(this.numMoveSeconds_ValueChanged);
            // 
            // chkFast
            // 
            this.chkFast.Appearance = System.Windows.Forms.Appearance.Button;
            this.chkFast.Location = new System.Drawing.Point(122, 98);
            this.chkFast.Name = "chkFast";
            this.chkFast.Size = new System.Drawing.Size(70, 26);
            this.chkFast.TabIndex = 16;
            this.chkFast.Text = "Fast";
            this.chkFast.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.chkFast.UseVisualStyleBackColor = true;
            // 
            // btDecHigh2
            // 
            this.btDecHigh2.Location = new System.Drawing.Point(158, 66);
            this.btDecHigh2.Name = "btDecHigh2";
            this.btDecHigh2.Size = new System.Drawing.Size(34, 26);
            this.btDecHigh2.TabIndex = 14;
            this.btDecHigh2.Text = ">>";
            this.btDecHigh2.UseVisualStyleBackColor = true;
            this.btDecHigh2.Click += new System.EventHandler(this.btDecHigh2_Click);
            // 
            // btDecHigh
            // 
            this.btDecHigh.Location = new System.Drawing.Point(122, 66);
            this.btDecHigh.Name = "btDecHigh";
            this.btDecHigh.Size = new System.Drawing.Size(34, 26);
            this.btDecHigh.TabIndex = 13;
            this.btDecHigh.Text = ">";
            this.btDecHigh.UseVisualStyleBackColor = true;
            this.btDecHigh.MouseCaptureChanged += new System.EventHandler(this.ArrowHold_Release);
            this.btDecHigh.MouseDown += new System.Windows.Forms.MouseEventHandler(this.ArrowHold_MouseDown);
            this.btDecHigh.MouseLeave += new System.EventHandler(this.ArrowHold_Release);
            this.btDecHigh.MouseUp += new System.Windows.Forms.MouseEventHandler(this.ArrowHold_MouseUp);
            // 
            // btDecLow
            // 
            this.btDecLow.Location = new System.Drawing.Point(86, 66);
            this.btDecLow.Name = "btDecLow";
            this.btDecLow.Size = new System.Drawing.Size(34, 26);
            this.btDecLow.TabIndex = 12;
            this.btDecLow.Text = "<";
            this.btDecLow.UseVisualStyleBackColor = true;
            this.btDecLow.MouseCaptureChanged += new System.EventHandler(this.ArrowHold_Release);
            this.btDecLow.MouseDown += new System.Windows.Forms.MouseEventHandler(this.ArrowHold_MouseDown);
            this.btDecLow.MouseLeave += new System.EventHandler(this.ArrowHold_Release);
            this.btDecLow.MouseUp += new System.Windows.Forms.MouseEventHandler(this.ArrowHold_MouseUp);
            // 
            // btDecLow2
            // 
            this.btDecLow2.Location = new System.Drawing.Point(50, 66);
            this.btDecLow2.Name = "btDecLow2";
            this.btDecLow2.Size = new System.Drawing.Size(34, 26);
            this.btDecLow2.TabIndex = 11;
            this.btDecLow2.Text = "<<";
            this.btDecLow2.UseVisualStyleBackColor = true;
            this.btDecLow2.Click += new System.EventHandler(this.btDecLow2_Click);
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(10, 70);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(36, 13);
            this.label2.TabIndex = 33;
            this.label2.Text = "Dec. :";
            // 
            // btRaHigh2
            // 
            this.btRaHigh2.Location = new System.Drawing.Point(158, 32);
            this.btRaHigh2.Name = "btRaHigh2";
            this.btRaHigh2.Size = new System.Drawing.Size(34, 26);
            this.btRaHigh2.TabIndex = 10;
            this.btRaHigh2.Text = ">>";
            this.btRaHigh2.UseVisualStyleBackColor = true;
            this.btRaHigh2.Click += new System.EventHandler(this.btRaHigh2_Click);
            // 
            // btRaHigh
            // 
            this.btRaHigh.Location = new System.Drawing.Point(122, 32);
            this.btRaHigh.Name = "btRaHigh";
            this.btRaHigh.Size = new System.Drawing.Size(34, 26);
            this.btRaHigh.TabIndex = 9;
            this.btRaHigh.Text = ">";
            this.btRaHigh.UseVisualStyleBackColor = true;
            this.btRaHigh.MouseCaptureChanged += new System.EventHandler(this.ArrowHold_Release);
            this.btRaHigh.MouseDown += new System.Windows.Forms.MouseEventHandler(this.ArrowHold_MouseDown);
            this.btRaHigh.MouseLeave += new System.EventHandler(this.ArrowHold_Release);
            this.btRaHigh.MouseUp += new System.Windows.Forms.MouseEventHandler(this.ArrowHold_MouseUp);
            // 
            // btRaLow
            // 
            this.btRaLow.Location = new System.Drawing.Point(86, 32);
            this.btRaLow.Name = "btRaLow";
            this.btRaLow.Size = new System.Drawing.Size(34, 26);
            this.btRaLow.TabIndex = 8;
            this.btRaLow.Text = "<";
            this.btRaLow.UseVisualStyleBackColor = true;
            this.btRaLow.MouseCaptureChanged += new System.EventHandler(this.ArrowHold_Release);
            this.btRaLow.MouseDown += new System.Windows.Forms.MouseEventHandler(this.ArrowHold_MouseDown);
            this.btRaLow.MouseLeave += new System.EventHandler(this.ArrowHold_Release);
            this.btRaLow.MouseUp += new System.Windows.Forms.MouseEventHandler(this.ArrowHold_MouseUp);
            // 
            // btRaLow2
            // 
            this.btRaLow2.Location = new System.Drawing.Point(50, 32);
            this.btRaLow2.Name = "btRaLow2";
            this.btRaLow2.Size = new System.Drawing.Size(34, 26);
            this.btRaLow2.TabIndex = 7;
            this.btRaLow2.Text = "<<";
            this.btRaLow2.UseVisualStyleBackColor = true;
            this.btRaLow2.Click += new System.EventHandler(this.btRaLow2_Click);
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(10, 36);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(34, 13);
            this.label1.TabIndex = 32;
            this.label1.Text = "R.A. :";
            // 
            // lblCardMount
            // 
            this.lblCardMount.AutoSize = true;
            this.lblCardMount.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblCardMount.Location = new System.Drawing.Point(10, 8);
            this.lblCardMount.Name = "lblCardMount";
            this.lblCardMount.Size = new System.Drawing.Size(87, 15);
            this.lblCardMount.TabIndex = 0;
            this.lblCardMount.Text = "Mount control";
            // 
            // pnlCardActions
            // 
            this.pnlCardActions.Controls.Add(this.btSTOP);
            this.pnlCardActions.Controls.Add(this.btAutoPark);
            this.pnlCardActions.Controls.Add(this.btPark);
            this.pnlCardActions.Controls.Add(this.lblCardActions);
            this.pnlCardActions.Location = new System.Drawing.Point(10, 314);
            this.pnlCardActions.Margin = new System.Windows.Forms.Padding(0, 0, 0, 10);
            this.pnlCardActions.Name = "pnlCardActions";
            this.pnlCardActions.Size = new System.Drawing.Size(210, 150);
            this.pnlCardActions.TabIndex = 3;
            this.pnlCardActions.Tag = "card";
            // 
            // btSTOP
            // 
            this.btSTOP.Location = new System.Drawing.Point(10, 98);
            this.btSTOP.Name = "btSTOP";
            this.btSTOP.Size = new System.Drawing.Size(190, 34);
            this.btSTOP.TabIndex = 16;
            this.btSTOP.Tag = "danger";
            this.btSTOP.Text = "STOP";
            this.btSTOP.Click += new System.EventHandler(this.btCancel_Click);
            // 
            // btAutoPark
            // 
            this.btAutoPark.Location = new System.Drawing.Point(10, 64);
            this.btAutoPark.Name = "btAutoPark";
            this.btAutoPark.Size = new System.Drawing.Size(190, 28);
            this.btAutoPark.TabIndex = 15;
            this.btAutoPark.Text = "Slave to Reference";
            this.btAutoPark.UseVisualStyleBackColor = true;
            this.btAutoPark.Click += new System.EventHandler(this.btAutoPark_Click);
            // 
            // btPark
            // 
            this.btPark.Location = new System.Drawing.Point(10, 30);
            this.btPark.Name = "btPark";
            this.btPark.Size = new System.Drawing.Size(190, 28);
            this.btPark.TabIndex = 1;
            this.btPark.Text = "Park";
            this.btPark.UseVisualStyleBackColor = true;
            this.btPark.Click += new System.EventHandler(this.btPark_Click);
            // 
            // lblCardActions
            // 
            this.lblCardActions.AutoSize = true;
            this.lblCardActions.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblCardActions.Location = new System.Drawing.Point(10, 8);
            this.lblCardActions.Name = "lblCardActions";
            this.lblCardActions.Size = new System.Drawing.Size(48, 15);
            this.lblCardActions.TabIndex = 0;
            this.lblCardActions.Text = "Actions";
            // 
            // pnlCardAccessories
            // 
            this.pnlCardAccessories.Controls.Add(this.btLightOFF);
            this.pnlCardAccessories.Controls.Add(this.btLightON);
            this.pnlCardAccessories.Controls.Add(this.lblCardAccessories);
            this.pnlCardAccessories.Location = new System.Drawing.Point(10, 474);
            this.pnlCardAccessories.Margin = new System.Windows.Forms.Padding(0, 0, 0, 10);
            this.pnlCardAccessories.Name = "pnlCardAccessories";
            this.pnlCardAccessories.Size = new System.Drawing.Size(210, 86);
            this.pnlCardAccessories.TabIndex = 4;
            this.pnlCardAccessories.Tag = "card";
            // 
            // btLightOFF
            // 
            this.btLightOFF.Location = new System.Drawing.Point(109, 30);
            this.btLightOFF.Name = "btLightOFF";
            this.btLightOFF.Size = new System.Drawing.Size(91, 28);
            this.btLightOFF.TabIndex = 3;
            this.btLightOFF.Text = "Light OFF";
            this.btLightOFF.UseVisualStyleBackColor = true;
            this.btLightOFF.Click += new System.EventHandler(this.btLightOFF_Click);
            // 
            // btLightON
            // 
            this.btLightON.Location = new System.Drawing.Point(10, 30);
            this.btLightON.Name = "btLightON";
            this.btLightON.Size = new System.Drawing.Size(91, 28);
            this.btLightON.TabIndex = 2;
            this.btLightON.Text = "Light ON";
            this.btLightON.UseVisualStyleBackColor = true;
            this.btLightON.Click += new System.EventHandler(this.btLightON_ClickAsync);
            // 
            // lblCardAccessories
            // 
            this.lblCardAccessories.AutoSize = true;
            this.lblCardAccessories.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblCardAccessories.Location = new System.Drawing.Point(10, 8);
            this.lblCardAccessories.Name = "lblCardAccessories";
            this.lblCardAccessories.Size = new System.Drawing.Size(71, 15);
            this.lblCardAccessories.TabIndex = 0;
            this.lblCardAccessories.Text = "Accessories";
            // 
            // btSettings
            // 
            this.btSettings.Image = ((System.Drawing.Image)(resources.GetObject("btSettings.Image")));
            this.btSettings.Location = new System.Drawing.Point(10, 570);
            this.btSettings.Margin = new System.Windows.Forms.Padding(0);
            this.btSettings.Name = "btSettings";
            this.btSettings.Size = new System.Drawing.Size(210, 30);
            this.btSettings.TabIndex = 5;
            this.btSettings.Text = "Settings";
            this.btSettings.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText;
            this.btSettings.UseVisualStyleBackColor = true;
            this.btSettings.Click += new System.EventHandler(this.btSettings_Click);
            // 
            // timerImage
            // 
            this.timerImage.Interval = 250;
            this.timerImage.Tick += new System.EventHandler(this.timerImage_Tick);
            // 
            // timerMountStat
            // 
            this.timerMountStat.Enabled = true;
            this.timerMountStat.Interval = 500;
            this.timerMountStat.Tick += new System.EventHandler(this.timerMountStat_Tick);
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(876, 690);
            this.Controls.Add(this.pnlImageBorder);
            this.Controls.Add(this.pnlSidebar);
            this.Controls.Add(this.pnlToolbar);
            this.MinimumSize = new System.Drawing.Size(760, 638);
            this.Name = "MainForm";
            this.Text = "Telescope Visual Parking";
            this.Deactivate += new System.EventHandler(this.MainForm_Deactivate);
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.MainForm_FormClosing);
            this.Load += new System.EventHandler(this.MainForm_Load);
            ((System.ComponentModel.ISupportInitialize)(this.picCurrent)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numMoveSeconds)).EndInit();
            this.pnlImageBorder.ResumeLayout(false);
            this.pnlToolbar.ResumeLayout(false);
            this.pnlToolbar.PerformLayout();
            this.pnlSidebar.ResumeLayout(false);
            this.pnlCardConnection.ResumeLayout(false);
            this.pnlCardConnection.PerformLayout();
            this.pnlCardPosition.ResumeLayout(false);
            this.pnlCardPosition.PerformLayout();
            this.pnlCardMount.ResumeLayout(false);
            this.pnlCardMount.PerformLayout();
            this.pnlCardActions.ResumeLayout(false);
            this.pnlCardActions.PerformLayout();
            this.pnlCardAccessories.ResumeLayout(false);
            this.pnlCardAccessories.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion
        private System.Windows.Forms.PictureBox picCurrent;
        private System.Windows.Forms.Panel pnlImageBorder;
        private System.Windows.Forms.Panel pnlToolbar;
        private System.Windows.Forms.CheckBox chkImageSize;
        private System.Windows.Forms.Button btThemeToggle;
        private System.Windows.Forms.ComboBox cmbReferenceImage;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.ComboBox cmbImageToShow;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.FlowLayoutPanel pnlSidebar;
        private System.Windows.Forms.Label lblMoveTime;
        private System.Windows.Forms.NumericUpDown numMoveSeconds;
        private System.Windows.Forms.CheckBox chkFast;
        private System.Windows.Forms.Panel pnlCardConnection;
        private System.Windows.Forms.Label lblConnectionStatus;
        private ThemedButton btConnect;
        private System.Windows.Forms.Label lblCardConnection;
        private System.Windows.Forms.Panel pnlCardPosition;
        private System.Windows.Forms.Label lblCardPosition;
        private System.Windows.Forms.Label lblRaCaption;
        private System.Windows.Forms.Label lblRaValue;
        private System.Windows.Forms.Label lblDecCaption;
        private System.Windows.Forms.Label lblDecValue;
        private System.Windows.Forms.Label lblAltCaption;
        private System.Windows.Forms.Label lblAltValue;
        private System.Windows.Forms.Label lblAzCaption;
        private System.Windows.Forms.Label lblAzValue;
        private System.Windows.Forms.Label lblPierCaption;
        private System.Windows.Forms.Label lblPierValue;
        private System.Windows.Forms.Panel pnlCardMount;
        private ThemedButton btDecHigh2;
        private ThemedButton btDecHigh;
        private ThemedButton btDecLow;
        private ThemedButton btDecLow2;
        private System.Windows.Forms.Label label2;
        private ThemedButton btRaHigh2;
        private ThemedButton btRaHigh;
        private ThemedButton btRaLow;
        private ThemedButton btRaLow2;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label lblCardMount;
        private System.Windows.Forms.Panel pnlCardActions;
        private ThemedButton btSTOP;
        private ThemedButton btAutoPark;
        private ThemedButton btPark;
        private System.Windows.Forms.Label lblCardActions;
        private System.Windows.Forms.Panel pnlCardAccessories;
        private ThemedButton btLightOFF;
        private ThemedButton btLightON;
        private System.Windows.Forms.Label lblCardAccessories;
        private ThemedButton btSettings;
        private System.Windows.Forms.Timer timerImage;
        private System.Windows.Forms.Timer timerMountStat;
    }
}
