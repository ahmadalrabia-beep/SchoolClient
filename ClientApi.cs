using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading.Tasks;

namespace SchoolClientApp
{
    public class RoomItem
    {
        public int id { get; set; }
        public string name { get; set; } = "";
        public string device_ip { get; set; } = "";
        public string mode { get; set; } = "";
        public string sender { get; set; } = "";
        public long last_seen { get; set; }
    }

    public class UserInfo
    {
        public string username { get; set; } = "";
        public string full_name { get; set; } = "";
        public string role { get; set; } = "";
    }

    public static class ClientApi
    {
        private static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(15) };
        public static string ServerIP = "";
        public static UserInfo CurrentUser = null;
        private static string cfgFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SchoolClient_cfg.txt");

        public static void LoadSavedIP()
        {
            if (File.Exists(cfgFile)) ServerIP = File.ReadAllText(cfgFile).Trim();
        }

        public static void SaveIP(string ip)
        {
            ServerIP = ip.Trim();
            File.WriteAllText(cfgFile, ServerIP);
        }

        public static async Task<string> AutoDiscoverAsync()
        {
            string localIp = "";
            foreach (var ip in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
            {
                if (ip.AddressFamily == AddressFamily.InterNetwork && !ip.ToString().StartsWith("172."))
                { localIp = ip.ToString(); break; }
            }
            if (!localIp.Contains('.')) return "";
            string prefix = localIp.Substring(0, localIp.LastIndexOf('.') + 1);
            string found = "";
            var tasks = new List<Task>();
            for (int i = 1; i <= 254; i++)
            {
                string testIp = prefix + i;
                tasks.Add(Task.Run(async () =>
                {
                    try
                    {
                        using var c = new HttpClient { Timeout = TimeSpan.FromMilliseconds(700) };
                        string res = await c.GetStringAsync($"http://{testIp}:8090/hello");
                        if (res.StartsWith("SCHOOL_SERVER_OK")) found = testIp;
                    }
                    catch { }
                }));
            }
            await Task.WhenAll(tasks);
            if (!string.IsNullOrEmpty(found)) SaveIP(found);
            return found;
        }

        public static async Task<UserInfo> LoginAsync(string ip, string user, string pass)
        {
            string url = $"http://{ip}:8090/api/login?u={Uri.EscapeDataString(user)}&p={Uri.EscapeDataString(pass)}";
            var resp = await http.GetAsync(url);
            if (!resp.IsSuccessStatusCode) return null;
            string json = await resp.Content.ReadAsStringAsync();
            CurrentUser = JsonSerializer.Deserialize<UserInfo>(json);
            SaveIP(ip);
            return CurrentUser;
        }

        public static async Task<List<RoomItem>> GetRoomsAsync()
        {
            string json = await http.GetStringAsync($"http://{ServerIP}:8090/api/rooms");
            return JsonSerializer.Deserialize<List<RoomItem>>(json) ?? new();
        }

        public static async Task<bool> SendCommandAsync(string target, string mode, string text, string filePath)
        {
            string senderLabel = $"{CurrentUser.role}: {CurrentUser.full_name}";
            string ext = (mode == "media" && File.Exists(filePath)) ? Path.GetExtension(filePath) : "";
            string url = $"http://{ServerIP}:8090/api/command?target={target}&mode={mode}&text={Uri.EscapeDataString(text)}&sender={Uri.EscapeDataString(senderLabel)}&ext={Uri.EscapeDataString(ext)}";

            HttpContent body = (mode == "media" && File.Exists(filePath))
                ? new ByteArrayContent(await File.ReadAllBytesAsync(filePath))
                : new StringContent("");

            var resp = await http.PostAsync(url, body);
            return resp.IsSuccessStatusCode;
        }
    }
}
