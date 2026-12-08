using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SchoolClientApp
{
    public class RoomInfo
    {
        public int id { get; set; }
        public string name { get; set; } = "";
        public string device_ip { get; set; } = "";
        public string mac_address { get; set; } = "";
        public string mode { get; set; } = "idle";
        public string sender { get; set; } = "";
        public long last_seen { get; set; }
    }

    public class UserInfo
    {
        public string username { get; set; } = "";
        public string full_name { get; set; } = "";
        public string role { get; set; } = "";
    }

    public class ModernCard : Panel
    {
        public int Radius { get; set; } = 14;
        public Color BorderColor { get; set; } = Color.FromArgb(226, 232, 240);
        public ModernCard() { BackColor = Color.White; Padding = new Padding(15); DoubleBuffered = true; ResizeRedraw = true; }
        protected override void OnResize(EventArgs e) { base.OnResize(e); if (Width > 0 && Height > 0) { using var p = GetPath(); Region = new Region(p); } Invalidate(); }
        private GraphicsPath GetPath()
        {
            var path = new GraphicsPath(); int d = Radius * 2;
            path.AddArc(0, 0, d, d, 180, 90); path.AddArc(Width - d - 1, 0, d, d, 270, 90);
            path.AddArc(Width - d - 1, Height - d - 1, d, d, 0, 90); path.AddArc(0, Height - d - 1, d, d, 90, 90);
            path.CloseFigure(); return path;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; base.OnPaint(e);
            using var path = GetPath(); using var pen = new Pen(BorderColor, 1); e.Graphics.DrawPath(pen, path);
        }
    }

    public static class ClientUI
    {
        public static readonly Color DarkTeal = Color.FromArgb(14, 58, 64);
        public static readonly Color Emerald = Color.FromArgb(13, 148, 136);
        public static readonly Color SlateBg = Color.FromArgb(241, 245, 249);

        public static Button MakeBtn(string text, Color bg, Size size) => new Button
        {
            Text = text, Size = size, BackColor = bg, ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), FlatAppearance = { BorderSize = 0 }
        };

        public static Panel MakeStatCard(string title, string icon, out Label valLbl, Color cardBg)
        {
            var card = new ModernCard { Dock = DockStyle.Fill, BackColor = cardBg, BorderColor = cardBg, Margin = new Padding(5, 0, 5, 0), Padding = new Padding(16, 8, 16, 8) };
            valLbl = new Label { Text = "0", Dock = DockStyle.Right, Width = 75, ForeColor = Color.White, Font = new Font("Segoe UI", 22f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter };
            var tLbl = new Label { Text = $"{icon}  {title}", Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
            card.Controls.Add(tLbl); card.Controls.Add(valLbl); return card;
        }
    }

    public static class ClientApi
    {
        public static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(90) };

        public static string GetMacAddress()
        {
            try
            {
                var nic = NetworkInterface.GetAllNetworkInterfaces()
                    .FirstOrDefault(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback && n.GetPhysicalAddress().GetAddressBytes().Length == 6);
                if (nic != null)
                {
                    var bytes = nic.GetPhysicalAddress().GetAddressBytes();
                    return string.Join(":", bytes.Select(b => b.ToString("X2")));
                }
            }
            catch { }
            return "";
        }

        public static string GetDeviceQuery(string userTitle)
        {
            string mac = Uri.EscapeDataString(GetMacAddress());
            string dev = Uri.EscapeDataString(Environment.MachineName);
            string type = Uri.EscapeDataString("💻 حاسب مكتبي");
            string who = Uri.EscapeDataString(userTitle);
            return $"who={who}&mac={mac}&dev={dev}&type={type}";
        }

        public static Task<string> DiscoverServerAsync()
        {
            return Task.Run(() =>
            {
                try
                {
                    using var udp = new UdpClient();
                    udp.EnableBroadcast = true;
                    udp.Client.ReceiveTimeout = 1500;
                    byte[] msg = Encoding.UTF8.GetBytes("FIND_SCHOOL_SERVER");
                    udp.Send(msg, msg.Length, new IPEndPoint(IPAddress.Broadcast, 8895));
                    var ep = new IPEndPoint(IPAddress.Any, 0);
                    byte[] reply = udp.Receive(ref ep);
                    string str = Encoding.UTF8.GetString(reply);
                    if (str.StartsWith("SCHOOL_SERVER_HERE|")) return str.Split('|')[1].Trim();
                }
                catch { }
                return "";
            });
        }
    }
}
