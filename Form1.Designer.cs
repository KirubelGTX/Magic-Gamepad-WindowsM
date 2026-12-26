namespace Magic_Gamepad
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources =
                new System.ComponentModel.ComponentResourceManager(typeof(Form1));

            this.panelBackground = new System.Windows.Forms.Panel();
            this.panelCard = new System.Windows.Forms.Panel();
            this.labelStatus = new System.Windows.Forms.Label();
            this.labelStatusSub = new System.Windows.Forms.Label();
            this.panelDivider = new System.Windows.Forms.Panel();
            this.panelIPRow = new System.Windows.Forms.Panel();
            this.labelIPTitle = new System.Windows.Forms.Label();
            this.labelIP = new System.Windows.Forms.Label();

            this.panelBackground.SuspendLayout();
            this.panelCard.SuspendLayout();
            this.panelIPRow.SuspendLayout();
            this.SuspendLayout();

            // ── panelBackground ───────────────────────────────────────────────
            this.panelBackground.BackColor = System.Drawing.Color.FromArgb(18, 20, 40);
            this.panelBackground.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelBackground.Location = new System.Drawing.Point(0, 0);
            this.panelBackground.Name = "panelBackground";
            this.panelBackground.Size = new System.Drawing.Size(800, 450);
            this.panelBackground.TabIndex = 0;
            
            this.labelControllerIssue = new System.Windows.Forms.Label();
            this.labelControllerIssue.Name = "labelControllerIssue";
            this.labelControllerIssue.Text = "Controller slot assignment issue detected: This happens rarely, but some games may fail to detect the controller properly.\nYou can continue using the app, or restart it for the best compatibility.";
            this.labelControllerIssue.ForeColor = System.Drawing.Color.Yellow;
            this.labelControllerIssue.Font = new System.Drawing.Font(
                "Segoe UI",
                10F,
                System.Drawing.FontStyle.Regular,
                System.Drawing.GraphicsUnit.Point,
                ((byte)(0)));
            this.labelControllerIssue.Size = new System.Drawing.Size(800, 50);
            this.labelControllerIssue.Location = new System.Drawing.Point(0, 395);
            this.labelControllerIssue.Visible = false;
            this.labelControllerIssue.TextAlign =
                System.Drawing.ContentAlignment.MiddleCenter;


            this.panelBackground.Controls.Add(this.labelControllerIssue);
            this.panelBackground.Controls.Add(this.panelCard);

            // ── panelCard (BIGGER CENTER CARD) ───────────────────────────────
            this.panelCard.BackColor = System.Drawing.Color.FromArgb(38, 45, 85);
            this.panelCard.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.panelCard.Location = new System.Drawing.Point(120, 55);
            this.panelCard.Name = "panelCard";
            this.panelCard.Size = new System.Drawing.Size(560, 340);
            this.panelCard.TabIndex = 0;

            this.panelCard.Controls.Add(this.labelStatus);
            this.panelCard.Controls.Add(this.labelStatusSub);
            this.panelCard.Controls.Add(this.panelDivider);
            this.panelCard.Controls.Add(this.panelIPRow);

            // ── labelStatus ───────────────────────────────────────────────────
            this.labelStatus.AutoSize = false;
            this.labelStatus.BackColor = System.Drawing.Color.Transparent;
            this.labelStatus.Font = new System.Drawing.Font(
                "Segoe UI",
                30F,
                System.Drawing.FontStyle.Bold,
                System.Drawing.GraphicsUnit.Point,
                ((byte)(0)));

            this.labelStatus.ForeColor =
                System.Drawing.Color.FromArgb(248, 250, 255);

            this.labelStatus.Location = new System.Drawing.Point(0, 70);
            this.labelStatus.Name = "labelStatus";
            this.labelStatus.Size = new System.Drawing.Size(558, 65);
            this.labelStatus.TabIndex = 0;
            this.labelStatus.Text = "Disconnected";
            this.labelStatus.TextAlign =
                System.Drawing.ContentAlignment.MiddleCenter;

            // ── labelStatusSub ────────────────────────────────────────────────
            this.labelStatusSub.AutoSize = false;
            this.labelStatusSub.BackColor = System.Drawing.Color.Transparent;

            this.labelStatusSub.Font = new System.Drawing.Font(
                "Segoe UI",
                10F,
                System.Drawing.FontStyle.Regular,
                System.Drawing.GraphicsUnit.Point,
                ((byte)(0)));

            this.labelStatusSub.ForeColor =
                System.Drawing.Color.FromArgb(180, 190, 255);

            this.labelStatusSub.Location = new System.Drawing.Point(0, 135);
            this.labelStatusSub.Name = "labelStatusSub";
            this.labelStatusSub.Size = new System.Drawing.Size(558, 24);
            this.labelStatusSub.TabIndex = 1;
            this.labelStatusSub.Text =
                "Waiting for a device to connect...";
            this.labelStatusSub.TextAlign =
                System.Drawing.ContentAlignment.MiddleCenter;

            // ── panelDivider ──────────────────────────────────────────────────
            this.panelDivider.BackColor =
                System.Drawing.Color.FromArgb(90, 110, 210);

            this.panelDivider.Location = new System.Drawing.Point(40, 185);
            this.panelDivider.Name = "panelDivider";
            this.panelDivider.Size = new System.Drawing.Size(480, 1);
            this.panelDivider.TabIndex = 2;

            // ── panelIPRow ────────────────────────────────────────────────────
            this.panelIPRow.BackColor =
                System.Drawing.Color.FromArgb(52, 60, 110);

            this.panelIPRow.Location = new System.Drawing.Point(40, 210);
            this.panelIPRow.Name = "panelIPRow";
            this.panelIPRow.Size = new System.Drawing.Size(480, 72);
            this.panelIPRow.TabIndex = 3;

            this.panelIPRow.Controls.Add(this.labelIPTitle);
            this.panelIPRow.Controls.Add(this.labelIP);

            // ── labelIPTitle ──────────────────────────────────────────────────
            this.labelIPTitle.AutoSize = false;
            this.labelIPTitle.BackColor = System.Drawing.Color.Transparent;

            this.labelIPTitle.Font = new System.Drawing.Font(
                "Courier New",
                8F,
                System.Drawing.FontStyle.Bold,
                System.Drawing.GraphicsUnit.Point,
                ((byte)(0)));

            this.labelIPTitle.ForeColor =
                System.Drawing.Color.FromArgb(90, 170, 255);

            this.labelIPTitle.Location = new System.Drawing.Point(0, 8);
            this.labelIPTitle.Name = "labelIPTitle";
            this.labelIPTitle.Size = new System.Drawing.Size(480, 18);
            this.labelIPTitle.TabIndex = 0;
            this.labelIPTitle.Text = "IP ADDRESS";
            this.labelIPTitle.TextAlign =
                System.Drawing.ContentAlignment.MiddleCenter;

            // ── labelIP ───────────────────────────────────────────────────────
            this.labelIP.AutoSize = false;
            this.labelIP.BackColor = System.Drawing.Color.Transparent;

            this.labelIP.Font = new System.Drawing.Font(
                "Courier New",
                16F,
                System.Drawing.FontStyle.Bold,
                System.Drawing.GraphicsUnit.Point,
                ((byte)(0)));

            // Bright green IP text
            this.labelIP.ForeColor =
                System.Drawing.Color.FromArgb(120, 255, 180);

            this.labelIP.Location = new System.Drawing.Point(0, 28);
            this.labelIP.Name = "labelIP";
            this.labelIP.Size = new System.Drawing.Size(480, 34);
            this.labelIP.TabIndex = 1;
            this.labelIP.Text = "Not Available";
            this.labelIP.TextAlign =
                System.Drawing.ContentAlignment.MiddleCenter;

            // ── Form1 ────────────────────────────────────────────────────────
            this.AutoScaleDimensions =
                new System.Drawing.SizeF(6F, 13F);

            this.AutoScaleMode =
                System.Windows.Forms.AutoScaleMode.Font;

            this.BackColor =
                System.Drawing.Color.FromArgb(18, 20, 40);

            this.ClientSize = new System.Drawing.Size(800, 450);

            this.Controls.Add(this.panelBackground);

            this.ForeColor =
                System.Drawing.Color.FromArgb(245, 247, 255);

            this.FormBorderStyle =
                System.Windows.Forms.FormBorderStyle.FixedSingle;

            this.Icon = Properties.Resources.icon;

            this.MaximizeBox = false;
            this.Name = "Form1";
            this.Text = "Magic Gamepad M";

            this.Load +=
                new System.EventHandler(this.Form1_Load);

            this.panelIPRow.ResumeLayout(false);
            this.panelCard.ResumeLayout(false);
            this.panelBackground.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion
        private System.Windows.Forms.Label labelControllerIssue;
        private System.Windows.Forms.Panel panelBackground;
        private System.Windows.Forms.Panel panelCard;
        private System.Windows.Forms.Label labelStatus;
        private System.Windows.Forms.Label labelStatusSub;
        private System.Windows.Forms.Panel panelDivider;
        private System.Windows.Forms.Panel panelIPRow;
        private System.Windows.Forms.Label labelIPTitle;
        private System.Windows.Forms.Label labelIP;
    }
}