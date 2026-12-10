using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace SchoolClientApp
{
    public partial class ClientForm : Form
    {
        private ComboBox cmbRepeat;
        private Label lblDurTitle;
        private string[] selectedFiles = Array.Empty<string>();

        private void BuildSendCard(TableLayoutPanel mainBox)
        {
            var cardSend = new ModernCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 12) };
            grid = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 6 };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120f)); grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95f)); grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 85f)); grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));
            for (int i = 0; i < 3; i++) grid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.3f));

            var topBar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
            var lblSec = new Label { Text = "مركز البث وإرسال التنبيهات للفصول (اضغط Enter للإرسال الفوري)", AutoSize = true, ForeColor = ClientUI.DarkTeal, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), Margin = new Padding(0, 5, 15, 0) };
            var btnProj = ClientUI.MakeBtn("📽 التحكم بالبروجكترات وحالتها", Color.FromArgb(30, 58, 138), new Size(210, 28));
            btnProj.Click += (s, e) => OpenProjectorsDialog();
            topBar.Controls.AddRange(new Control[] { lblSec, btnProj });
            grid.Controls.Add(topBar, 0, 0); grid.SetColumnSpan(topBar, 6);

            grid.Controls.Add(MakeLbl("الشاشة المستهدفة:"), 0, 1); cmbTarget = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList }; grid.Controls.Add(cmbTarget, 1, 1);
            grid.Controls.Add(MakeLbl("نوع العرض:"), 2, 1); cmbMode = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbMode.Items.AddRange(new object[]
            {
                "رابط فيديو / بث (يوتيوب، تيك توك، ريلز)",
                "صورة / ألبوم صور / فيديو / صوت",
                "إعلان نصي + نطق صوتي",
                "إعلان نصي فقط + نغمة تنبيه",
                "إنهاء العرض (شاشة الساعة)"
            });
            cmbMode.SelectedIndexChanged += (s, e) => UpdateModeUI(); grid.Controls.Add(cmbMode, 3, 1);

            lblVoice = MakeLbl("نوع الصوت:"); grid.Controls.Add(lblVoice, 4, 1);
            cmbVoice = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbVoice.Items.AddRange(new object[] { "الصوت الطبيعي (القياسي)" });
            cmbVoice.SelectedIndex = 0; grid.Controls.Add(cmbVoice, 5, 1);

            lblDynamic = MakeLbl("رابط الفيديو / البث:"); grid.Controls.Add(lblDynamic, 0, 2);
            holder = new Panel { Dock = DockStyle.Fill }; livePanel = new Panel { Dock = DockStyle.Fill };
            txtUrl = new TextBox { Dock = DockStyle.Fill, RightToLeft = RightToLeft.No };
            txtUrl.KeyDown += async (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await SendCmd(); } };
            var btnPaste = ClientUI.MakeBtn("📋 لصق", ClientUI.DarkTeal, new Size(85, 30)); btnPaste.Dock = DockStyle.Left;
            btnPaste.Click += (s, e) => { if (Clipboard.ContainsText()) { txtUrl.Text = Clipboard.GetText().Trim(); txtUrl.Focus(); } };
            livePanel.Controls.Add(txtUrl); livePanel.Controls.Add(btnPaste);

            txtMsg = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "اكتب نص الإعلان هنا ثم اضغط Enter للإرسال...", Visible = false };
            txtMsg.KeyDown += async (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await SendCmd(); } };

            filePanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Visible = false };
            var btnPick = ClientUI.MakeBtn("اختيار ملف / صور...", Color.FromArgb(71, 85, 105), new Size(165, 30));
            lblFile = new Label { Text = "لم يتم اختيار ملف (يمكنك تحديد عدة صور للألبوم)", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(10, 6, 10, 0) };
            btnPick.Click += (s, e) =>
            {
                using var ofd = new OpenFileDialog { Multiselect = true, Filter = "Media & Images|*.jpg;*.jpeg;*.png;*.mp4;*.mp3;*.wav" };
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    selectedFiles = ofd.FileNames;
                    selectedFile = ofd.FileName;
                    lblFile.Text = selectedFiles.Length > 1 ? $"تم تحديد ألبوم من ({selectedFiles.Length}) صور" : Path.GetFileName(selectedFile);
                    UpdateMediaDurationUI();
                }
            };
            filePanel.Controls.AddRange(new Control[] { btnPick, lblFile });

            holder.Controls.AddRange(new Control[] { livePanel, txtMsg, filePanel });
            grid.Controls.Add(holder, 1, 2); grid.SetColumnSpan(holder, 4);

            durPanel = new Panel { Dock = DockStyle.Fill, Visible = false, Padding = new Padding(6, 0, 0, 0) };
            cmbDur = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbDur.Items.AddRange(new object[] { "30 ثانية", "دقيقة واحدة (60 ثانية)", "دقيقتان (120 ثانية)", "5 دقائق (300 ثانية)", "مفتوح (بدون مؤقت)" });
            cmbDur.SelectedIndex = 1;

            cmbRepeat = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Visible = false };
            cmbRepeat.Items.AddRange(new object[] { "مرة واحدة (بحسب طول المقطع)", "تكرار مرتين (2)", "تكرار 3 مرات (3)", "تكرار 5 مرات (5)" });
            cmbRepeat.SelectedIndex = 0;

            lblDurTitle = new Label { Text = "مدة العرض:", Dock = DockStyle.Left, Width = 82, TextAlign = ContentAlignment.MiddleLeft };
            durPanel.Controls.Add(cmbDur); durPanel.Controls.Add(cmbRepeat); durPanel.Controls.Add(lblDurTitle);
            grid.Controls.Add(durPanel, 3, 2); grid.SetColumnSpan(durPanel, 2);

            btnSend = ClientUI.MakeBtn("🚀 تنفيذ الإرسال الآن", ClientUI.Emerald, new Size(190, 36));
            btnSend.Dock = DockStyle.Fill; btnSend.Click += async (s, e) => await SendCmd(); grid.Controls.Add(btnSend, 5, 2);

            cmbMode.SelectedIndex = 2; cardSend.Controls.Add(grid); mainBox.Controls.Add(cardSend, 0, 1);
        }

        private void BuildRoomsList(TableLayoutPanel mainBox)
        {
            var cardList = new ModernCard { Dock = DockStyle.Fill };
            lvRooms = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true, BorderStyle = BorderStyle.None, BackColor = Color.White, Font = new Font("Segoe UI", 10f), RightToLeft = RightToLeft.Yes, RightToLeftLayout = true };
            lvRooms.Columns.Add("الرقم", 80); lvRooms.Columns.Add("اسم الفصل / الشاشة", 250); lvRooms.Columns.Add("حالة الاتصال", 160); lvRooms.Columns.Add("الوضع الحالي", 160); lvRooms.Columns.Add("آخر مرسل", 220);
            cardList.Controls.Add(lvRooms); mainBox.Controls.Add(cardList, 0, 2);
        }

        private Label MakeLbl(string txt) => new Label { Text = txt, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
    }
}
