using System;
using System.Linq;
using static System.Math;

namespace Ridge
{
    public partial class Game
    {
        internal Lobby lobby;
        internal string invite = "";
        internal bool publicHost;
        int roomPage;
        float joinDeadline;
        string joining;
        bool keyboardOpen;
        string RoomLabel => session.code == Lobby.Public ? "PUBLIC" : Lobby.Format(session.code);

        bool OpenLobby()
        {
            if (lobby != null && !lobby.failed) return true;
            CloseLobby();
            try { lobby = new Lobby(); return true; }
            catch (Exception ex)
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                UnityEngine.Debug.LogWarning("Multiplayer service startup / "+ex);
                status = ex is InvalidOperationException && ex.InnerException!=null ? ex.Message :
                    "Quest lobby startup failed ("+ex.GetType().Name+").";
#else
                status = ex is System.IO.FileNotFoundException ? "Missing Lobby folder. Extract the full Windows ZIP." :
                    "Could not launch the Lobby helper. Check Lobby/node.exe.";
#endif
                return false;
            }
        }
        void CloseLobby()
        {
            lobby?.Dispose();
            lobby = null;
        }
        internal void ReturnToBrowser(string reason = "")
        {
            Fresh();
            page = Page.Join;
            field = 2;
            keyboardOpen = publicHost = false;
            roomPage = 0;
            status = reason;
            if (OpenLobby()) lobby.Browse();
        }
        internal void JoinRoom(string id = null)
        {
            if (id == null && invite.Length != 12)
            {
                status = "Enter all 12 characters of the private invite.";
                field = 2;
                return;
            }
            if (!OpenLobby()) return;
            joining = id == null ? invite : Lobby.Public;
            lobby.Join(joining, id);
            joinDeadline = now + 24;
            page = Page.Wait;
            status = "";
        }
        void UpdateLobby()
        {
            if (lobby == null) return;
            var msg = lobby.Poll();
            if (page == Page.Wait)
            {
                if (msg?.type == "connect" && !session.Remote)
                    session.Connect("127.0.0.1", joining, settings.name, msg.port, msg.id);
                if (lobby.failed || msg?.type == "failed" || now > joinDeadline)
                    ReturnToBrowser(joining == Lobby.Public ? "Lobby unreachable. Check the list and retry." : "No reachable host. Check your code and retry.");
            }
            else if (session.Serving && Live && !S.ended)
                lobby.Publish(session);
        }
        void Connect()
        {
            Panel("Multiplayer");
            if (page != Page.Join) return;
            if (lobby == null || lobby.failed || !lobby.ready)
            {
                bool failed = lobby == null || lobby.failed;
                Text(failed ? "Multiplayer could not start" : "Starting multiplayer...",212,225,27,failed ? Red : Amber);
                if (failed)
                {
                    Text(lobby?.failure ?? status,212,276,19,Ghost);
                    if (Button("RETRY",212,332,273,62,true,26)) ReturnToBrowser();
                }
                return;
            }
            Text(lobby.status, 693, 94, 20, lobby.listed ? Sea : Ghost);
            Text("CALL SIGN", 213, 171, 19, Ghost);
            if (Button(settings.name + (field == 0 ? "_" : ""), 334, 158, 296, 43, field == 0, 20))
            {
                field = 0;
                keyboardOpen = vr;
            }
            Text("Up to 4 hunters per expedition", 760, 169, 19, Ghost);
            if (k.tab) field = field == 2 ? 0 : 2;
            if (field == 0)
            {
                if (k.del && settings.name.Length > 0) settings.name = settings.name.Substring(0, settings.name.Length - 1);
                foreach (char ch in k.typed ?? "")
                    if (settings.name.Length < 15 && (ch < 128 && char.IsLetterOrDigit(ch) || ch == '-' || ch == '_')) settings.name += ch;
            }
            else
            {
                if (k.del && invite.Length > 0) invite = invite.Substring(0, invite.Length - 1);
                invite = Lobby.Normalize(invite + k.typed);
            }
            if (vr && keyboardOpen)
            {
                Text(field == 0 ? "Edit call sign" : "Invite   " + Lobby.Format(invite), 212, 272, 22, Amber);
                Keyboard(329);
                if (Button("DONE", 212, 500, 185, 42, true)) keyboardOpen = false;
                return;
            }

            Rect(736, 228, 2, 359, 0x39463e);
            Text("PUBLIC LOBBIES", 212, 237, 23, Paper);
            if (Button("REFRESH", 581, 228, 127, 39, false, 18))
            {
                if (lobby == null || lobby.failed) ReturnToBrowser();
                else { lobby.Refresh(); status = ""; }
            }
            var rooms = lobby?.rooms;
            int count = rooms?.Count ?? 0;
            int pages = Max(1, (count + 3) / 4);
            roomPage = Min(roomPage, pages - 1);
            if (count == 0)
            {
                Rect(212, 283, 496, 224, 0x182620);
                Text("No public lobbies found yet", 460, 366, 22, Ghost, 255, true);
                Text("Host a public run to start one.", 460, 401, 18, Sea, 255, true);
            }
            for (int row = 0; row < 4 && 4 * roomPage + row < count; row++)
            {
                var room = rooms[4 * roomPage + row];
                float y = 281 + row * 60;
                Rect(212, y, 496, 54, 0x1d2b25);
                Text(room.name, 226, y + 6, 20, Paper);
                Text("Day " + room.day + "   /   " + (room.lan ? "LAN" : room.relay ? "Photon" : room.ms + " ms"), 226, y + 30, 16, Ghost);
                Text(room.online + "/4", 445, y + 14, 20, Sea);
                if (room.online == 4) Text("FULL", 581, y + 15, 18, Ghost);
                else if (Button(room.used == 4 ? "REJOIN" : "JOIN", 554, y + 6, 146, 42, false, 19))
                {
                    JoinRoom(room.id);
                    return;
                }
            }
            if (pages > 1)
            {
                if (Button("< PREV", 212, 536, 115, 40, false, 18)) roomPage = (roomPage + pages - 1) % pages;
                Text((roomPage + 1) + " / " + pages, 460, 545, 19, Ghost, 255, true);
                if (Button("NEXT >", 593, 536, 115, 40, false, 18)) roomPage = (roomPage + 1) % pages;
            }
            Text("PRIVATE INVITE", 764, 237, 23, Paper);
            if (Button((invite == "" ? "Enter code" : Lobby.Format(invite)) + (field == 2 ? "_" : ""), 764, 281, 196, 44, field == 2, 19))
            {
                field = 2;
                keyboardOpen = vr;
            }
            if (Button("JOIN", 970, 281, 95, 44, false, 19) || k.accept && field == 2) { JoinRoom(); return; }
            Text("HOST A RUN", 764, 368, 23, Paper);
            if (Button("PRIVATE", 764, 407, 147, 41, !publicHost, 19)) publicHost = false;
            if (Button("PUBLIC", 918, 407, 147, 41, publicHost, 19)) publicHost = true;
            Text(publicHost ? "Anyone can find and join you." : "Only players with your code.", 765, 461, 18, publicHost ? Amber : Ghost);
            if (Button("HOST NEW", 764, 492, 301, 43, false, 20))
            {
                replaceAsHost = true;
                if (session.CanResume) page = Page.Confirm;
                else Start(true);
                return;
            }
            if (session.CanResume && Button("RESUME AS HOST", 764, 543, 301, 43, false, 20)) { Start(true, true); return; }
            Rect(212, 605, 853, 1, 0x556057);
            Text(status == "" ? "Peer-to-peer   /   Peers can see your network address. Voice is optional." : status,
                212, 622, 18, status == "" ? Ghost : Amber);
        }
    }
}
