// RumbleSender: catches game rumble from a virtual pad and sends it to phones.
// Message format: rumble:<player 1-4, 0 = any>:<large 0-255>:<small 0-255>
using Nefarius.ViGEm.Client.Targets;
using System;
using System.Diagnostics;
using System.Linq;
using WebSocketSharp.Server;

namespace Magic_Gamepad
{
    public static class RumbleSender
    {
        // Attach: listens to one pad's rumble, calls send.
        public static void Attach(IXbox360Controller pad, int player, Action<string> send)
        {
            pad.FeedbackReceived += (s, e) => send($"rumble:{player}:{e.LargeMotor}:{e.SmallMotor}");
        }

        // SendWifi: sends to approved Wi-Fi phones only, calls Sessions.SendTo.
        public static void SendWifi(WebSocketServer server, string message)
        {
            if (server == null || !server.IsListening) return;
            try
            {
                var sessions = server.WebSocketServices["/"].Sessions;
                foreach (var session in sessions.Sessions.ToList())
                {
                    bool approved;
                    lock (Form1.usersLock)
                        approved = Form1.connectedUsers.Contains(session.Context.UserEndPoint.Address.ToString());
                    if (approved) sessions.SendTo(message, session.ID);
                }
            }
            catch (Exception ex) { Debug.WriteLine($"Rumble Wi-Fi send failed: {ex.Message}"); }
        }
    }
}
