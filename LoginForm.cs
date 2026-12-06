using System;
using System.Drawing;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SchoolClientApp
{
    public class LoginForm : Form
    {
        public string ServerIp { get; private set; } = "";
        public UserInfo CurrentUser { get; private set; }
        private TextBox txtIp, txtUser, txtPass;
        private Label lblScan;

        public LoginForm()
        {
            Text = "تسجيل الدخول — البث المدرسي الذكي (v2.0)";
            Size = new Size(460, 400); StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
            RightToLeft = RightToLeft.Yes; RightToLeftLayout = true;
            Font = new Font("Segoe UI", 10f); BackColor = ClientUI.SlateBg;

            var top = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = ClientUI.DarkTeal };
            top.Controls.Add(new Label { Text = "🏫  بوابة الإدارة — ثانوية دار الحكمة", Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 12f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter });

            var p = new Panel { Dock = DockStyle.Fill, Padding = new Padding(30, 18, 30, 18) };
            txtIp = new TextBox { Location = new Point(30, 38), Width = 380, RightToLeft = RightToLeft.No };
            lblScan = new Label { Text = "⏳ جاري البحث التلقائي عن السيرفر...", Location = new Point(30, 68), Width = 380, ForeColor = ClientUI.Emerald, Font = new Font("Segoe UI", 9f) };
            txtUser = new TextBox { Location = new Point(30, 118), Width = 380, RightToLeft = RightToLeft.No, PlaceholderText = "wakeel / admin / morshed" };
            txtPass = new TextBox { Location = new Point(30, 178), Width = 380, RightToLeft = RightToLeft.No, UseSystemPasswordChar = true };
            var btn = ClientUI.MakeBtn("🔐 دخول إلى لوحة التحكم", ClientUI.Emerald, new Size(380, 42));
            btn.Location = new Point(30, 230);
            btn.Click += async (s, e) => await DoLogin(btn);

            p.Controls.AddRange(new Control[] {
                new Label { Text = "عنوان IP السيرفر المركزي:", Location = new Point(30, 14), AutoSize = true }, txtIp, lblScan,
                new Label { Text = "اسم المستخدم:", Location = new Point(30, 94), AutoSize = true }, txtUser,
                new Label { Text = "كلمة المرور:", Location = new Point(30, 154), AutoSize = true }, txtPass, btn
            });
            Controls.Add(p); Controls.Add(top); AcceptButton = btn;
            Shown += async (s, e) => { string ip = await ClientApi.DiscoverServerAsync(); if (!string.IsNullOrEmpty(ip)) { txtIp.Text = ip; lblScan.Text = "✅ تم اكتشاف السيرفر تلقائياً: " + ip; } };
        }

        private async Task DoLogin(Button btn)
        {
            string ip = txtIp.Text.Trim(), u = txtUser.Text.Trim(), p = txtPass.Text.Trim();
            if (string.IsNullOrEmpty(ip) || string.IsNullOrEmpty(u) || string.IsNullOrEmpty(p)) { MessageBox.Show("يرجى تعبئة جميع الحقول."); return; }
            btn.Enabled = false; btn.Text = "⏳ جاري التحقق...";
            try
            {
                var res = await ClientApi.Http.GetAsync($"http://{ip}:8090/api/login?u={Uri.EscapeDataString(u)}&p={Uri.EscapeDataString(p)}");
                if (!res.IsSuccessStatusCode) { MessageBox.Show("بيانات الدخول غير صحيحة."); return; }
                CurrentUser = JsonSerializer.Deserialize<UserInfo>(await res.Content.ReadAsStringAsync());
                ServerIp = ip; DialogResult = DialogResult.OK; Close();
            }
            catch { MessageBox.Show("تعذر الاتصال بالسيرفر! تأكد من تشغيل السيرفر."); }
            finally { btn.Enabled = true; btn.Text = "🔐 دخول إلى لوحة التحكم"; }
        }
    }
}
