using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace SchoolClientApp
{
    public class ClientMainForm : Form
    {
        private ListView lvRooms;
        private TextBox txtLiveUrl, txtMsg;
        private ComboBox cmbTarget, cmbMode;
        private Label lblFile, lblDynamic;
        private FlowLayoutPanel filePanel;
        private string selectedFile = "";

        public ClientMainForm()
        {
            var u = ClientApi.CurrentUser;
            Text = $"نظام البث المدرسي — {u.role}: {u.full_name} (v1.0)";
            Size = new Size(980, 660);
            MinimumSize = new Size(840, 560);
            StartPosition = FormStartPosition.CenterScreen;
            RightToLeft = RightToLeft.Yes; RightToLeftLayout = true;
            Font = new Font("Segoe UI", 10f);
            BackColor = Color.FromArgb(243, 246, 250);

            var topBar = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.FromArgb(15, 23, 42), Padding = new Padding(18, 10, 18, 10) };
            var lblWelcome = new Label
            {
                Text = $"  مرحباً بك ({u.role}: {u.full_name})   |   متصل بالسيرفر المركزي: {ClientApi.ServerIP}",
                Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 11.5f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft
            };
            topBar.Controls.Add(lblWelcome);

            var mainBox = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Padding = new Padding(18, 14, 18, 14) };
            mainBox.RowStyles.Add(new RowStyle(SizeType.Absolute, 165f));
            mainBox.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var cardSend = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(14), Margin = new Padding(0, 0, 0, 12) };
            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 4 };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130f)); grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110f)); grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            for (int i = 0; i < 3; i++) grid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.3f));

            var lblSec = new Label { Text = $"إرسال محتوى أو تنبيه باسم ({u.role}: {u.full_name})", AutoSize = true, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold) };
            grid.Controls.Add(lblSec, 0, 0); grid.SetColumnSpan(lblSec, 4);

            grid.Controls.Add(MakeLbl("الشاشة المستهدفة:"), 0, 1);
            cmbTarget = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            grid.Controls.Add(cmbTarget, 1, 1);

            grid.Controls.Add(MakeLbl("نوع العرض:"), 2, 1);
            cmbMode = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbMode.Items.AddRange(new object[] { "بث مباشر (يوتيوب أو محلي)", "ملف صورة أو فيديو أو صوت (MP4/MP3)", "إعلان نصي + نطق صوتي عاجل", "إنهاء العرض (شاشة الساعة الهادئة)" });
            cmbMode.SelectedIndexChanged += (s, e) => UpdateModeUI();
            grid.Controls.Add(cmbMode, 3, 1);

            lblDynamic = MakeLbl("رابط البث المباشر:");
            grid.Controls.Add(lblDynamic, 0, 2);

            var holder = new Panel { Dock = DockStyle.Fill };
            txtLiveUrl = new TextBox { Dock = DockStyle.Fill, Text = $"http://{ClientApi.ServerIP}/live_stream", RightToLeft = RightToLeft.No };
            txtMsg = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "اكتب نص التنبيه ليظهر ويُقرأ صوتياً في الفصول...", Visible = false };
            filePanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Visible = false };
            var btnPick = MakeBtn("اختيار ملف (صورة/فيديو/صوت)...", Color.FromArgb(71, 85, 105), new Size(210, 30));
            lblFile = new Label { Text = "لم يتم اختيار ملف", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(10, 6, 10, 0) };
            btnPick.Click += (s, e) => { using var ofd = new OpenFileDialog { Filter = "Media|*.jpg;*.jpeg;*.png;*.mp4;*.mp3;*.wav" }; if (ofd.ShowDialog() == DialogResult.OK) { selectedFile = ofd.FileName; lblFile.Text = Path.GetFileName(selectedFile); } };
            filePanel.Controls.AddRange(new Control[] { btnPick, lblFile });
            holder.Controls.AddRange(new Control[] { txtLiveUrl, txtMsg, filePanel });
            grid.Controls.Add(holder, 1, 2); grid.SetColumnSpan(holder, 2);

            var btnSend = MakeBtn("تنفيذ الإرسال الآن", Color.FromArgb(37, 99, 235), new Size(190, 34));
            btnSend.Dock = DockStyle.Fill;
            btnSend.Click += async (s, e) => await DoSend(btnSend);
            grid.Controls.Add(btnSend, 3, 2);

            cmbMode.SelectedIndex = 0;
            cardSend.Controls.Add(grid); mainBox.Controls.Add(cardSend, 0, 0);

            lvRooms = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true, BackColor = Color.White, RightToLeft = RightToLeft.Yes, RightToLeftLayout = true };
            lvRooms.Columns.Add("الرقم", 75); lvRooms.Columns.Add("اسم الفصل / الشاشة", 250); lvRooms.Columns.Add("حالة الاتصال", 150); lvRooms.Columns.Add("الوضع الحالي", 160); lvRooms.Columns.Add("آخر مرسل", 220);
            mainBox.Controls.Add(lvRooms, 0, 1);

            Controls.Add(mainBox); Controls.Add(topBar);
            _ = RefreshRooms();
            var timer = new System.Windows.Forms.Timer { Interval = 3000 };
            timer.Tick += async (s, e) => await RefreshRooms();
            timer.Start();
        }

        private void UpdateModeUI()
        {
            int idx = cmbMode.SelectedIndex;
            txtLiveUrl.Visible = (idx == 0); filePanel.Visible = (idx == 1); txtMsg.Visible = (idx == 2);
            lblDynamic.Text = idx switch { 0 => "رابط البث المباشر:", 1 => "ملف العرض:", 2 => "نص الإعلان:", _ => "" };
        }

        private async System.Threading.Tasks.Task DoSend(Button btn)
        {
            string mode = cmbMode.SelectedIndex switch { 0 => "live", 1 => "media", 2 => "text", _ => "idle" };
            string text = mode == "live" ? txtLiveUrl.Text.Trim() : (mode == "text" ? txtMsg.Text.Trim() : "");
            string target = cmbTarget.SelectedIndex <= 0 ? "all" : cmbTarget.SelectedItem.ToString().Split('-')[0].Trim();

            btn.Enabled = false; btn.Text = "جاري الإرسال...";
            bool ok = await ClientApi.SendCommandAsync(target, mode, text, selectedFile);
            btn.Enabled = true; btn.Text = "تنفيذ الإرسال الآن";
            if (ok) { await RefreshRooms(); MessageBox.Show("تم الإرسال بنجاح تام!", "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information); }
            else MessageBox.Show("تعذر الإرسال، تحقق من الاتصال بالسيرفر.", "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private async System.Threading.Tasks.Task RefreshRooms()
        {
            try
            {
                var list = await ClientApi.GetRoomsAsync();
                long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                int sel = cmbTarget.SelectedIndex;
                cmbTarget.Items.Clear();
                cmbTarget.Items.Add($"جميع الشاشات ({list.Count})");
                foreach (var r in list) cmbTarget.Items.Add($"{r.id} - {r.name}");
                cmbTarget.SelectedIndex = (sel >= 0 && sel < cmbTarget.Items.Count) ? sel : 0;

                lvRooms.BeginUpdate(); lvRooms.Items.Clear();
                foreach (var r in list)
                {
                    bool on = (now - r.last_seen) < 35;
                    var lvi = new ListViewItem(r.id.ToString());
                    lvi.SubItems.Add(r.name); lvi.SubItems.Add(on ? "● متصل" : "○ غير متصل");
                    lvi.SubItems.Add(r.mode); lvi.SubItems.Add(r.sender);
                    lvi.ForeColor = on ? Color.FromArgb(22, 163, 74) : Color.Gray;
                    lvRooms.Items.Add(lvi);
                }
                lvRooms.EndUpdate();
            }
            catch { }
        }

        private Label MakeLbl(string t) => new Label { Text = t, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        private Button MakeBtn(string t, Color bg, Size sz) => new Button { Text = t, Size = sz, BackColor = bg, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), FlatAppearance = { BorderSize = 0 } };

        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            using var login = new LoginForm();
            if (login.ShowDialog() == DialogResult.OK) Application.Run(new ClientMainForm());
        }
    }
}
