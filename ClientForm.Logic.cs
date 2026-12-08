using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SchoolClientApp
{
    public partial class ClientForm : Form
    {
        private void OpenLiveStudio(bool startAsAudioOnly)
        {
            string target = cmbTarget.SelectedIndex <= 0 ? "all" : cmbTarget.SelectedItem.ToString().Split('-')[0].Trim();
            string senderName = $"{user.full_name} ({user.role})";

            using var studio = new LiveStudioDialog(serverIp, senderName, startAsAudioOnly, async (isLive, audioOnly) =>
            {
                string mode = isLive ? "live" : "idle";
                string content = isLive ? (audioOnly ? $"http://{serverIp}:8090/live_stream#radio" : $"http://{serverIp}:8090/live_stream") : "";
                string title = isLive ? (audioOnly ? $"إذاعة حية — {senderName}" : $"بث مباشر — {senderName}") : senderName;

                try
                {
                    string url = $"http://{serverIp}:8090/api/command?target={target}&mode={mode}&text={Uri.EscapeDataString(content)}&sender={Uri.EscapeDataString(title)}";
                    await ClientApi.Http.PostAsync(url, new StringContent(""));
                    await RefreshRooms();
                }
                catch { }
            });
            studio.ShowDialog();
        }

        private void UpdateModeUI()
        {
            int idx = cmbMode.SelectedIndex;
            bool showDur = (idx == 1 || idx == 2);
            livePanel.Visible = (idx == 0);
            filePanel.Visible = (idx == 1);
            txtMsg.Visible = (idx == 2);
            lblVoice.Visible = (idx == 2);
            cmbVoice.Visible = (idx == 2);
            durPanel.Visible = showDur;
            grid.SetColumnSpan(holder, showDur ? 2 : 4);
            lblDynamic.Text = idx switch
            {
                0 => "رابط الفيديو / البث:",
                1 => "ملف العرض:",
                2 => "نص الإعلان:",
                _ => ""
            };
            if (idx == 0) { txtUrl.Clear(); txtUrl.Focus(); }
            if (idx == 2) txtMsg.Focus();
        }

        private async Task SendCmd()
        {
            if (WebcamStreamer.IsStreaming)
            {
                WebcamStreamer.StopPreview();
                WebcamStreamer.StopLive();
            }

            string mode = cmbMode.SelectedIndex switch { 0 => "live", 1 => "media", 2 => "text", _ => "idle" };
            string target = cmbTarget.SelectedIndex <= 0 ? "all" : cmbTarget.SelectedItem.ToString().Split('-')[0].Trim();
            string text = mode == "live" ? txtUrl.Text.Trim() : (mode == "text" ? txtMsg.Text.Trim() : "");
            int dur = (mode == "text" || mode == "media") ? (cmbDur.SelectedIndex switch { 0 => 30, 1 => 60, 2 => 120, 3 => 300, _ => 0 }) : 0;
            string senderName = $"{user.full_name} ({user.role})";

            btnSend.Enabled = false;
            btnSend.Text = "⏳ جاري الإرسال...";
            try
            {
                string ext = (mode == "media" && File.Exists(selectedFile)) ? Path.GetExtension(selectedFile) : "";
                string url = $"http://{serverIp}:8090/api/command?target={target}&mode={mode}&text={Uri.EscapeDataString(text)}&voice={cmbVoice.SelectedIndex}&duration={dur}&sender={Uri.EscapeDataString(senderName)}&ext={ext}";
                HttpContent body = !string.IsNullOrEmpty(ext) ? new ByteArrayContent(File.ReadAllBytes(selectedFile)) : new StringContent("");
                var res = await ClientApi.Http.PostAsync(url, body);
                if (res.IsSuccessStatusCode)
                {
                    await RefreshRooms();
                    if (mode == "text") txtMsg.Clear();
                    if (mode == "live") txtUrl.Clear();
                }
            }
            catch
            {
                MessageBox.Show("فشل الإرسال! تأكد من الاتصال بالسيرفر.");
            }
            finally
            {
                btnSend.Enabled = true;
                btnSend.Text = "🚀 تنفيذ الإرسال الآن";
            }
        }

        private async Task RefreshRooms()
        {
            try
            {
                string q = ClientApi.GetDeviceQuery($"{user.full_name} ({user.role})");
                string json = await ClientApi.Http.GetStringAsync($"http://{serverIp}:8090/api/rooms?{q}");
                var list = JsonSerializer.Deserialize<List<RoomInfo>>(json) ?? new();

                lblConnStatus.Text = $"● متصل بالسيرفر ({serverIp})";
                lblConnStatus.ForeColor = ClientUI.Emerald;

                long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                int onCnt = list.Count(r => (now - r.last_seen) < 35);
                lblTotal.Text = list.Count.ToString();
                lblOn.Text = onCnt.ToString();
                lblOff.Text = (list.Count - onCnt).ToString();

                int sel = cmbTarget.SelectedIndex;
                cmbTarget.Items.Clear();
                cmbTarget.Items.Add("جميع الشاشات (" + list.Count + ")");
                foreach (var r in list) cmbTarget.Items.Add(r.id + " - " + r.name);
                cmbTarget.SelectedIndex = (sel >= 0 && sel < cmbTarget.Items.Count) ? sel : 0;

                lvRooms.BeginUpdate();
                lvRooms.Items.Clear();
                foreach (var r in list)
                {
                    bool on = (now - r.last_seen) < 35;
                    string modeAr = r.mode switch
                    {
                        "emergency" => "🚨 تنبيه طوارئ عاجل",
                        "error" => "⚠ تعذر تشغيل الرابط (عاد للساعة)",
                        "text" => "📢 إعلان نصي وصوتي",
                        "media" => "🖼 عرض صورة / ملف",
                        "live" => "📺 بث مباشر / فيديو",
                        _ => "🕒 وضع الساعة (انتظار)"
                    };
                    var lvi = new ListViewItem(r.id.ToString());
                    lvi.SubItems.Add(r.name);
                    lvi.SubItems.Add(on ? "● متصل الآن" : "○ غير متصل");
                    lvi.SubItems.Add(modeAr);
                    lvi.SubItems.Add(r.sender);
                    lvi.ForeColor = on ? ClientUI.Emerald : Color.FromArgb(185, 28, 28);
                    lvRooms.Items.Add(lvi);
                }
                lvRooms.EndUpdate();
            }
            catch
            {
                lblConnStatus.Text = $"⚠ انقطع الاتصال بالسيرفر ({serverIp}) — جاري إعادة المحاولة...";
                lblConnStatus.ForeColor = Color.FromArgb(220, 38, 38);
            }
        }
    }
}
