using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace SchoolClientApp
{
    public partial class ClientForm : Form
    {
        private string serverIp;
        private UserInfo user;
        private string selectedFile = "";
        private ListView lvRooms;
        private TextBox txtUrl, txtMsg;
        private ComboBox cmbTarget, cmbMode, cmbVoice, cmbDur;
        private Label lblFile, lblDynamic, lblVoice, lblTotal, lblOn, lblOff;
        private Panel livePanel, durPanel, holder;
        private FlowLayoutPanel filePanel;
        private TableLayoutPanel grid;
        private Button btnSend;

        public ClientForm(string ip, UserInfo u)
        {
            serverIp = ip;
            user = u;
            Text = $"البث المدرسي الذكي — {user.full_name} ({user.role}) [v2.0]";
            Size = new Size(1060, 720);
            StartPosition = FormStartPosition.CenterScreen;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = new Font("Segoe UI", 10f);
            BackColor = ClientUI.SlateBg;

            var topBar = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = ClientUI.DarkTeal, Padding = new Padding(20, 10, 20, 10) };
            topBar.Controls.Add(new Label { Text = $"👤 {user.full_name} ({user.role})   |   السيرفر المركزي: {serverIp}", Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 11f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft });

            var mainBox = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1, Padding = new Padding(18, 14, 18, 14) };
            mainBox.RowStyles.Add(new RowStyle(SizeType.Absolute, 88f));
            mainBox.RowStyles.Add(new RowStyle(SizeType.Absolute, 185f));
            mainBox.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var statsRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0, 0, 0, 10) };
            for (int i = 0; i < 3; i++) statsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            statsRow.Controls.Add(ClientUI.MakeStatCard("إجمالي الشاشات", "🖥", out lblTotal, ClientUI.DarkTeal), 0, 0);
            statsRow.Controls.Add(ClientUI.MakeStatCard("المتصلة الآن", "✅", out lblOn, ClientUI.Emerald), 1, 0);
            statsRow.Controls.Add(ClientUI.MakeStatCard("غير المتصلة", "⚠", out lblOff, Color.FromArgb(220, 38, 38)), 2, 0);
            mainBox.Controls.Add(statsRow, 0, 0);

            var cardSend = new ModernCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 12) };
            grid = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 6 };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 85f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));
            for (int i = 0; i < 3; i++) grid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.3f));

            var lblSec = new Label { Text = "مركز البث وإرسال التنبيهات للفصول (اضغط Enter للإرسال الفوري)", AutoSize = true, ForeColor = ClientUI.DarkTeal, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold) };
            grid.Controls.Add(lblSec, 0, 0);
            grid.SetColumnSpan(lblSec, 6);
            grid.Controls.Add(MakeLbl("الشاشة المستهدفة:"), 0, 1);
            cmbTarget = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            grid.Controls.Add(cmbTarget, 1, 1);
            grid.Controls.Add(MakeLbl("نوع العرض:"), 2, 1);
            cmbMode = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbMode.Items.AddRange(new object[] { "رابط فيديو / بث (يوتيوب، تيك توك، ريلز)", "ملف صورة أو فيديو أو صوت", "إعلان نصي + نطق صوتي", "إنهاء العرض (شاشة الساعة)" });
            cmbMode.SelectedIndexChanged += (s, e) => UpdateModeUI();
            grid.Controls.Add(cmbMode, 3, 1);

            lblVoice = MakeLbl("نوع الصوت:");
            grid.Controls.Add(lblVoice, 4, 1);
            cmbVoice = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbVoice.Items.AddRange(new object[] { "الصوت القياسي (طبيعي وواضح)", "الصوت المحلي (بدون إنترنت)" });
            cmbVoice.SelectedIndex = 0;
            grid.Controls.Add(cmbVoice, 5, 1);

            lblDynamic = MakeLbl("رابط الفيديو / البث:");
            grid.Controls.Add(lblDynamic, 0, 2);
            holder = new Panel { Dock = DockStyle.Fill };
            livePanel = new Panel { Dock = DockStyle.Fill };
            txtUrl = new TextBox { Dock = DockStyle.Fill, RightToLeft = RightToLeft.No };
            txtUrl.KeyDown += async (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await SendCmd(); } };
            var btnPaste = ClientUI.MakeBtn("📋 لصق", ClientUI.DarkTeal, new Size(85, 30));
            btnPaste.Dock = DockStyle.Left;
            btnPaste.Click += (s, e) => { if (Clipboard.ContainsText()) { txtUrl.Text = Clipboard.GetText().Trim(); txtUrl.Focus(); } };
            livePanel.Controls.Add(txtUrl);
            livePanel.Controls.Add(btnPaste);

            txtMsg = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "اكتب نص الإعلان هنا ثم اضغط Enter للإرسال...", Visible = false };
            txtMsg.KeyDown += async (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await SendCmd(); } };

            filePanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Visible = false };
            var btnPick = ClientUI.MakeBtn("اختيار ملف (صورة/فيديو/صوت)...", Color.FromArgb(71, 85, 105), new Size(210, 30));
            lblFile = new Label { Text = "لم يتم اختيار ملف", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(10, 6, 10, 0) };
            btnPick.Click += (s, e) => { using var ofd = new OpenFileDialog { Filter = "Media|*.jpg;*.jpeg;*.png;*.mp4;*.mp3;*.wav" }; if (ofd.ShowDialog() == DialogResult.OK) { selectedFile = ofd.FileName; lblFile.Text = Path.GetFileName(selectedFile); } };
            filePanel.Controls.AddRange(new Control[] { btnPick, lblFile });

            holder.Controls.AddRange(new Control[] { livePanel, txtMsg, filePanel });
            grid.Controls.Add(holder, 1, 2);
            grid.SetColumnSpan(holder, 4);

            durPanel = new Panel { Dock = DockStyle.Fill, Visible = false, Padding = new Padding(6, 0, 0, 0) };
            cmbDur = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbDur.Items.AddRange(new object[] { "30 ثانية", "دقيقة واحدة (60 ثانية)", "دقيقتان (120 ثانية)", "5 دقائق (300 ثانية)", "مفتوح (بدون مؤقت)" });
            cmbDur.SelectedIndex = 1;
            durPanel.Controls.Add(cmbDur);
            durPanel.Controls.Add(new Label { Text = "مدة العرض:", Dock = DockStyle.Left, Width = 78, TextAlign = ContentAlignment.MiddleLeft });
            grid.Controls.Add(durPanel, 3, 2);
            grid.SetColumnSpan(durPanel, 2);

            btnSend = ClientUI.MakeBtn("🚀 تنفيذ الإرسال الآن", ClientUI.Emerald, new Size(190, 36));
            btnSend.Dock = DockStyle.Fill;
            btnSend.Click += async (s, e) => await SendCmd();
            grid.Controls.Add(btnSend, 5, 2);

            cmbMode.SelectedIndex = 2;
            cardSend.Controls.Add(grid);
            mainBox.Controls.Add(cardSend, 0, 1);

            var cardList = new ModernCard { Dock = DockStyle.Fill };
            lvRooms = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true, BorderStyle = BorderStyle.None, BackColor = Color.White, Font = new Font("Segoe UI", 10f), RightToLeft = RightToLeft.Yes, RightToLeftLayout = true };
            lvRooms.Columns.Add("الرقم", 80);
            lvRooms.Columns.Add("اسم الفصل / الشاشة", 250);
            lvRooms.Columns.Add("حالة الاتصال", 160);
            lvRooms.Columns.Add("الوضع الحالي", 160);
            lvRooms.Columns.Add("آخر مرسل", 220);
            cardList.Controls.Add(lvRooms);
            mainBox.Controls.Add(cardList, 0, 2);

            Controls.Add(mainBox);
            Controls.Add(topBar);
            _ = RefreshRooms();
            var timer = new System.Windows.Forms.Timer { Interval = 3000 };
            timer.Tick += async (s, e) => await RefreshRooms();
            timer.Start();
        }

        private Label MakeLbl(string txt) => new Label { Text = txt, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            using var login = new LoginForm();
            if (login.ShowDialog() == DialogResult.OK)
                Application.Run(new ClientForm(login.ServerIp, login.CurrentUser));
        }
    }
}
