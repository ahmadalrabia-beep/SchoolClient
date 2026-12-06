using System;
using System.Drawing;
using System.Windows.Forms;

namespace SchoolClientApp
{
    public class LoginForm : Form
    {
        private TextBox txtIp, txtUser, txtPass;
        private Label lblStatus;
        private Button btnLogin;

        public LoginForm()
        {
            Text = "تسجيل الدخول — نظام البث المدرسي (دار الحكمة)";
            Size = new Size(440, 390);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            RightToLeft = RightToLeft.Yes; RightToLeftLayout = true;
            Font = new Font("Segoe UI", 10f);
            BackColor = Color.FromArgb(243, 246, 250);

            var top = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.FromArgb(15, 23, 42) };
            top.Controls.Add(new Label { Text = "  بوابة الإدارة المدرسية (المدير / الوكيل / المرشد)", Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 11.5f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft });

            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 5, ColumnCount = 2, Padding = new Padding(22, 16, 22, 16) };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int i = 0; i < 4; i++) grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            ClientApi.LoadSavedIP();
            grid.Controls.Add(MakeLbl("IP السيرفر:"), 0, 0);
            txtIp = new TextBox { Dock = DockStyle.Fill, RightToLeft = RightToLeft.No, Text = ClientApi.ServerIP, PlaceholderText = "جاري البحث التلقائي..." };
            grid.Controls.Add(txtIp, 1, 0);

            grid.Controls.Add(MakeLbl("اسم المستخدم:"), 0, 1);
            txtUser = new TextBox { Dock = DockStyle.Fill, RightToLeft = RightToLeft.No, PlaceholderText = "admin / wakeel / morshed" };
            grid.Controls.Add(txtUser, 1, 1);

            grid.Controls.Add(MakeLbl("كلمة المرور:"), 0, 2);
            txtPass = new TextBox { Dock = DockStyle.Fill, RightToLeft = RightToLeft.No, PasswordChar = '●' };
            grid.Controls.Add(txtPass, 1, 2);

            lblStatus = new Label { Text = "جاري البحث عن السيرفر المركزي...", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(2, 132, 199), TextAlign = ContentAlignment.MiddleCenter };
            grid.Controls.Add(lblStatus, 0, 3); grid.SetColumnSpan(lblStatus, 2);

            btnLogin = new Button
            {
                Text = "دخول إلى لوحة الإرسال", Dock = DockStyle.Fill, BackColor = Color.FromArgb(22, 163, 74),
                ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), Cursor = Cursors.Hand
            };
            btnLogin.FlatAppearance.BorderSize = 0;
            btnLogin.Click += async (s, e) => await DoLogin();
            grid.Controls.Add(btnLogin, 0, 4); grid.SetColumnSpan(btnLogin, 2);

            Controls.Add(grid); Controls.Add(top);
            AcceptButton = btnLogin;

            Shown += async (s, e) => {
                if (string.IsNullOrEmpty(txtIp.Text))
                {
                    string ip = await ClientApi.AutoDiscoverAsync();
                    if (!string.IsNullOrEmpty(ip)) { txtIp.Text = ip; lblStatus.Text = "● تم العثور على السيرفر: " + ip; }
                    else lblStatus.Text = "أدخل عنوان IP السيرفر يدوياً";
                }
                else lblStatus.Text = "جاهز لتسجيل الدخول";
            };
        }

        private Label MakeLbl(string t) => new Label { Text = t, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };

        private async System.Threading.Tasks.Task DoLogin()
        {
            string ip = txtIp.Text.Trim();
            if (string.IsNullOrEmpty(ip) || string.IsNullOrEmpty(txtUser.Text) || string.IsNullOrEmpty(txtPass.Text))
            { MessageBox.Show("يرجى تعبئة جميع الحقول."); return; }

            btnLogin.Enabled = false;
            lblStatus.Text = "جاري التحقق من البيانات...";
            try
            {
                var u = await ClientApi.LoginAsync(ip, txtUser.Text, txtPass.Text);
                if (u != null) { DialogResult = DialogResult.OK; Close(); }
                else { lblStatus.Text = "⚠ اسم المستخدم أو كلمة المرور غير صحيحة"; lblStatus.ForeColor = Color.Red; }
            }
            catch { lblStatus.Text = "⚠ تعذر الاتصال بالسيرفر المركزي"; lblStatus.ForeColor = Color.Red; }
            btnLogin.Enabled = true;
        }
    }
}
