using System;
using System.Drawing;
using System.Net.Http;
using System.Windows.Forms;

namespace SchoolClientApp
{
    public partial class ClientForm : Form
    {
        private string serverIp; private UserInfo user; private string selectedFile = "";
        private ListView lvRooms; private TextBox txtUrl, txtMsg;
        private ComboBox cmbTarget, cmbMode, cmbVoice, cmbDur;
        private Label lblFile, lblDynamic, lblVoice, lblTotal, lblOn, lblOff, lblConnStatus;
        private Panel livePanel, durPanel, holder; private FlowLayoutPanel filePanel;
        private TableLayoutPanel grid; private Button btnSend;
        public bool IsLoggingOut { get; private set; } = false;

        public ClientForm(string ip, UserInfo u)
        {
            serverIp = ip; user = u;
            Text = $"البث المدرسي الذكي — {user.full_name} ({user.role}) [v2.8]";
            Size = new Size(1160, 740); StartPosition = FormStartPosition.CenterScreen;
            RightToLeft = RightToLeft.Yes; RightToLeftLayout = true; Font = new Font("Segoe UI", 10f); BackColor = ClientUI.SlateBg;

            var sideBar = new Panel { Dock = DockStyle.Left, Width = 235, BackColor = ClientUI.DarkTeal, Padding = new Padding(14, 18, 14, 18) };
            var lblBrand = new Label { Text = "البث المدرسي الذكي\nثانوية دار الحكمة", Dock = DockStyle.Top, Height = 62, ForeColor = Color.White, Font = new Font("Segoe UI", 13f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter };

            var btnEmergency = MakeSideBtn("🚨  تنبيه طوارئ عاجل", Color.FromArgb(185, 28, 28));
            btnEmergency.Click += async (s, e) =>
            {
                if (MessageBox.Show("هل تريد إرسال تنبيه طوارئ فوري لجميع الفصول الآن؟", "تأكيد الطوارئ", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    try
                    {
                        string senderName = $"🚨 طوارئ ({user.full_name})";
                        await ClientApi.Http.PostAsync($"http://{serverIp}:8090/api/command?target=all&mode=emergency&sender={Uri.EscapeDataString(senderName)}", new StringContent(""));
                        await RefreshRooms();
                    }
                    catch { MessageBox.Show("تعذر إرسال تنبيه الطوارئ!"); }
                }
            };

            var btnCamLive = MakeSideBtn("🎥  استوديو البث المباشر", Color.FromArgb(220, 38, 38)); btnCamLive.Click += (s, e) => OpenLiveStudio(false);
            var btnMicLive = MakeSideBtn("🎙  إذاعة صوتية حية", Color.FromArgb(217, 119, 6)); btnMicLive.Click += (s, e) => OpenLiveStudio(true);
            var lblVer = new Label { Text = "الإصدار v2.8\nبوابة الإدارة والوكلاء", Dock = DockStyle.Bottom, Height = 45, ForeColor = Color.LightGray, Font = new Font("Segoe UI", 9f), TextAlign = ContentAlignment.MiddleCenter };
            sideBar.Controls.AddRange(new Control[] { lblVer, btnMicLive, btnCamLive, btnEmergency, lblBrand });

            var topBar = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Color.White, Padding = new Padding(20, 10, 20, 10) };
            var lblUser = new Label { Text = $"👤 {user.full_name} ({user.role})", Dock = DockStyle.Left, Width = 310, ForeColor = ClientUI.DarkTeal, Font = new Font("Segoe UI", 11f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };

            var btnLogout = ClientUI.MakeBtn("🔄 تسجيل الخروج / تبديل الحساب", Color.FromArgb(185, 28, 28), new Size(215, 34));
            btnLogout.Dock = DockStyle.Right;
            btnLogout.Click += (s, e) =>
            {
                if (MessageBox.Show("هل تريد تسجيل الخروج والعودة لشاشة الدخول بحساب آخر؟", "تبديل الحساب", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    IsLoggingOut = true;
                    Close();
                }
            };

            lblConnStatus = new Label { Text = $"● متصل بالسيرفر ({serverIp})", Dock = DockStyle.Fill, ForeColor = ClientUI.Emerald, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter };
            topBar.Controls.Add(lblConnStatus);
            topBar.Controls.Add(btnLogout);
            topBar.Controls.Add(lblUser);

            var mainBox = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1, Padding = new Padding(18, 14, 18, 14) };
            mainBox.RowStyles.Add(new RowStyle(SizeType.Absolute, 88f)); mainBox.RowStyles.Add(new RowStyle(SizeType.Absolute, 185f)); mainBox.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var statsRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0, 0, 0, 10) };
            for (int i = 0; i < 3; i++) statsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            statsRow.Controls.Add(ClientUI.MakeStatCard("إجمالي الشاشات", "🖥", out lblTotal, ClientUI.DarkTeal), 0, 0);
            statsRow.Controls.Add(ClientUI.MakeStatCard("المتصلة الآن", "✅", out lblOn, ClientUI.Emerald), 1, 0);
            statsRow.Controls.Add(ClientUI.MakeStatCard("غير المتصلة", "⚠", out lblOff, Color.FromArgb(220, 38, 38)), 2, 0);
            mainBox.Controls.Add(statsRow, 0, 0);

            BuildSendCard(mainBox); BuildRoomsList(mainBox);
            Controls.Add(mainBox); Controls.Add(topBar); Controls.Add(sideBar);
            FormClosing += (s, e) =>
            {
                MicMonitor.Stop(); WebcamStreamer.StopPreview(); WebcamStreamer.StopLive();
                try { string mac = Uri.EscapeDataString(ClientApi.GetMacAddress()); ClientApi.Http.GetAsync($"http://{serverIp}:8090/api/logout?mac={mac}").Wait(800); } catch { }
            };
            _ = RefreshRooms();
            var timer = new System.Windows.Forms.Timer { Interval = 3000 }; timer.Tick += async (s, e) => await RefreshRooms(); timer.Start();
        }

        private Button MakeSideBtn(string text, Color bg) => new Button
        {
            Text = text, Dock = DockStyle.Top, Height = 44, BackColor = bg, ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(12, 0, 12, 0), Margin = new Padding(0, 0, 0, 8), Font = new Font("Segoe UI", 10f, FontStyle.Bold), FlatAppearance = { BorderSize = 0 }
        };
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            while (true)
            {
                using var login = new LoginForm();
                if (login.ShowDialog() != DialogResult.OK) break;

                using var client = new ClientForm(login.ServerIp, login.CurrentUser);
                Application.Run(client);

                if (!client.IsLoggingOut) break;
            }
        }
    }
}
