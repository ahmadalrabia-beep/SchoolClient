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

        private void UpdateMediaDurationUI()
        {
            bool isSingleVideoOrAudio = selectedFiles.Length == 1 &&
                (selectedFile.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase) ||
                 selectedFile.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) ||
                 selectedFile.EndsWith(".wav", StringComparison.OrdinalIgnoreCase));

            if (cmbMode.SelectedIndex == 1 && isSingleVideoOrAudio)
            {
                lblDurTitle.Text = "التكرار:";
                cmbDur.Visible = false;
                cmbRepeat.Visible = true;
            }
            else
            {
                lblDurTitle.Text = "مدة العرض:";
                cmbRepeat.Visible = false;
                cmbDur.Visible = true;
            }
        }

        private void UpdateModeUI()
        {
            int idx = cmbMode.SelectedIndex;
            bool showDur = (idx == 1 || idx == 2 || idx == 3);
            livePanel.Visible = (idx == 0);
            filePanel.Visible = (idx == 1);
            txtMsg.Visible = (idx == 2 || idx == 3);
            lblVoice.Visible = (idx == 2);
            cmbVoice.Visible = (idx == 2);
            durPanel.Visible = showDur;
            grid.SetColumnSpan(holder, showDur ? 2 : 4);
            lblDynamic.Text = idx switch
            {
                0 => "رابط الفيديو / البث:",
                1 => "ملف / ألبوم:",
                2 or 3 => "نص الإعلان:",
                _ => ""
            };
            if (idx == 1) UpdateMediaDurationUI();
            else { lblDurTitle.Text = "مدة العرض:"; cmbRepeat.Visible = false; cmbDur.Visible = true; }
            if (idx == 0) { txtUrl.Clear(); txtUrl.Focus(); }
            if (idx == 2 || idx == 3) txtMsg.Focus();
        }
        private async Task SendCmd()
        {
            if (WebcamStreamer.IsStreaming)
            {
                WebcamStreamer.StopPreview();
                WebcamStreamer.StopLive();
            }

            int idx = cmbMode.SelectedIndex;
            string mode = idx switch { 0 => "live", 1 => "media", 2 or 3 => "text", _ => "idle" };
            string target = cmbTarget.SelectedIndex <= 0 ? "all" : cmbTarget.SelectedItem.ToString().Split('-')[0].Trim();
            string text = mode == "live" ? txtUrl.Text.Trim() : (mode == "text" ? txtMsg.Text.Trim() : "");
            int dur = (mode == "text" || (mode == "media" && cmbDur.Visible)) ? (cmbDur.SelectedIndex switch { 0 => 30, 1 => 60, 2 => 120, 3 => 300, _ => 0 }) : 0;
            int voiceParam = (idx == 3) ? -1 : 0;
            int repeatParam = (cmbRepeat.Visible) ? (cmbRepeat.SelectedIndex switch { 1 => 2, 2 => 3, 3 => 5, _ => 1 }) : 1;
            string senderName = $"{user.full_name} ({user.role})";

            btnSend.Enabled = false;
            btnSend.Text = "⏳ جاري الإرسال...";
            try
            {
                string ext = (mode == "media" && File.Exists(selectedFile)) ? Path.GetExtension(selectedFile) : "";
                string url = $"http://{serverIp}:8090/api/command?target={target}&mode={mode}&text={Uri.EscapeDataString(text)}&voice={voiceParam}&duration={dur}&repeat={repeatParam}&sender={Uri.EscapeDataString(senderName)}&ext={ext}";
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

                private async Task SendSelectedProjectorsCmd(string cmd)
        {
            var ips = lvRooms.CheckedItems.Cast<ListViewItem>()
                .Select(i => i.Tag?.ToString() ?? "")
                .Where(x => !string.IsNullOrEmpty(x)).ToList();

            if (ips.Count == 0)
                ips = lvRooms.SelectedItems.Cast<ListViewItem>()
                    .Select(i => i.Tag?.ToString() ?? "")
                    .Where(x => !string.IsNullOrEmpty(x)).ToList();

            if (ips.Count == 0)
            {
                MessageBox.Show("يرجى وضع علامة صح (✔) أمام الفصل المربوط ببروجكتر أولاً.");
                return;
            }

            foreach (var ip in ips)
                await SendProjectorCmd(ip, cmd, false);

            await Task.Delay(1200);
            await RefreshRooms();
        }

        private async Task SendProjectorCmd(string ip, string cmd, bool refreshAfter = true)
        {
            try { await ClientApi.Http.PostAsync($"http://{serverIp}:8090/api/projector_cmd?ip={ip}&cmd={Uri.EscapeDataString(cmd)}", new StringContent("")); } catch { }
            if (refreshAfter)
            {
                await Task.Delay(1200);
                await RefreshRooms();
            }
        }

        private async Task RefreshRooms()
        {
            try
            {
                string q = ClientApi.GetDeviceQuery($"{user.full_name} ({user.role})");
                _ = ClientApi.Http.GetStringAsync($"http://{serverIp}:8090/api/rooms?{q}");

                string json = await ClientApi.Http.GetStringAsync($"http://{serverIp}:8090/api/unified_rooms");
                using var doc = JsonDocument.Parse(json);
                var items = doc.RootElement.EnumerateArray().ToList();

                lblConnStatus.Text = $"● متصل بالسيرفر ({serverIp})";
                lblConnStatus.ForeColor = ClientUI.Emerald;

                int onCnt = items.Count(el => el.GetProperty("box_online").GetBoolean());
                lblTotal.Text = items.Count.ToString();
                lblOn.Text = onCnt.ToString();
                lblOff.Text = (items.Count - onCnt).ToString();

                int sel = cmbTarget.SelectedIndex;
                cmbTarget.Items.Clear();
                cmbTarget.Items.Add("جميع الشاشات (" + items.Count + ")");
                foreach (var el in items)
                    cmbTarget.Items.Add(el.GetProperty("id").GetInt32() + " - " + el.GetProperty("name").GetString());
                cmbTarget.SelectedIndex = (sel >= 0 && sel < cmbTarget.Items.Count) ? sel : 0;

                var checkedRooms = lvRooms.CheckedItems.Cast<ListViewItem>().Select(i => i.Text).ToHashSet();
                lvRooms.BeginUpdate();
                lvRooms.Items.Clear();
                foreach (var el in items)
                {
                    int id = el.GetProperty("id").GetInt32();
                    bool on = el.GetProperty("box_online").GetBoolean();
                    string mode = el.GetProperty("mode").GetString() ?? "idle";
                    string projIp = el.GetProperty("proj_ip").GetString() ?? "";

                    string modeAr = mode switch
                    {
                        "emergency" => "🚨 تنبيه طوارئ عاجل",
                        "error" => "⚠ تعذر تشغيل الرابط",
                        "text" => "📢 إعلان نصي / تنبيه",
                        "media" => "🖼 عرض صورة / ألبوم",
                        "live" => "📺 بث مباشر / فيديو",
                        _ => "🕒 وضع الساعة (انتظار)"
                    };

                    var lvi = new ListViewItem(id.ToString())
                    {
                        Tag = projIp,
                        Checked = checkedRooms.Contains(id.ToString())
                    };
                    lvi.SubItems.Add(el.GetProperty("name").GetString() ?? "");
                    lvi.SubItems.Add(on ? "● متصل الآن" : "○ غير متصل");
                    lvi.SubItems.Add(el.GetProperty("proj_status").GetString() ?? "⚪ غير مربوط");
                    lvi.SubItems.Add(el.GetProperty("cam_status").GetString() ?? "⚪ غير مربوطة");
                    lvi.SubItems.Add(modeAr);
                    lvi.SubItems.Add(el.GetProperty("sender").GetString() ?? "");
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
