using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace Ridge
{
    public static partial class Checks
    {
        public static bool HasOneRoom(Game game) => game.lobby?.rooms.Count==1;
        public static void LobbyChecks(bool internet)
        {
            var root = Path.Combine(Path.GetTempPath(), "ridge-lobby-" + Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable("HUSH_TEST_GROUP", Guid.NewGuid().ToString("N"));
            string transport = Environment.GetEnvironmentVariable("HUSH_CHECK_TRANSPORT") ?? (internet ? "relay" : "lan");
            Environment.SetEnvironmentVariable("HUSH_TRANSPORT", transport);
            var timer = Stopwatch.StartNew();
            Game New(string profile)
            {
                var game = new Game(Path.Combine(root, profile));
                game.settings.name = profile;
                return game;
            }
            var host = New("Oak");
            var ash = New("Ash");
            var elm = New("Elm");
            var keys = new Keys();
            void Wait(Func<bool> condition, string label, int timeout = 12)
            {
                var start = timer.Elapsed;
                while (!condition())
                {
                    host.Step(keys, .012f);
                    ash.Step(keys, .012f);
                    elm.Step(keys, .012f);
                    if ((timer.Elapsed - start).TotalSeconds > (internet ? timeout + 22 : timeout))
                        throw new Exception("Lobby timeout " + label + " / " + string.Join(" | ", new[] { host, ash, elm }.Select(g => g.page + " " + g.status + " " + g.lobby?.status + " " + g.session.error)));
                    Thread.Sleep(10);
                }
                Expect(true, label + " (" + (int)(timer.Elapsed - start).TotalMilliseconds + "ms)");
            }
            void Open(Game g)
            {
                g.Step(new Keys { mx = 152, my = 402, click = true }, .01f);
                Expect(g.page == Page.Join && g.lobby != null, "open browser from title");
            }
            void Click(Game g, int x, int y) => g.Step(new Keys { mx = x, my = y, click = true }, .01f);
            void Private(Game g, string code)
            {
                g.Step(new Keys { typed = Lobby.Format(code).ToLowerInvariant() }, .01f);
                Click(g, 1000, 304);
                Expect(g.page == Page.Wait, "submit formatted private invitation");
            }
            try
            {
                Open(host);
                Click(host, 960, 424);
                Click(host, 801, 516);
                Expect(host.Live && host.session.code == Lobby.Public, "host public game without IP entry");
                host.S.animals.Clear();
                host.S.spawn = 1000;
                Open(ash);
                Open(elm);
                Wait(() => ash.lobby.rooms.Count == 1 && elm.lobby.rooms.Count == 1, "both browsers discover public game");
                var room = ash.lobby.rooms.Single();
                Expect(room.name == "Oak" && room.online == 1 && (transport == "relay" ? room.relay && !room.lan : transport == "lan" ? room.lan : transport != "dht" || !room.lan && !room.relay), "verified host name, transport and occupancy");
                Click(ash, 600, 303);
                Wait(() => ash.Live, "one-click public join");
                host.S.clock = 359.9f;
                Wait(() => ash.S.Night, "remote dusk");
                Click(elm, 600, 303);
                Wait(() => elm.Live && ash.S.players.Count == 3, "late night arrival");
                int oldSeat = ash.session.id, elmSeat = elm.session.id;
                Expect(elm.S.Night && oldSeat != elm.session.id && oldSeat != host.session.id, "ownership and shared night");
                // Synthetic microphone samples use the same sender, bridge,
                // receiver and game callback as the headset and desktop.
                var samples = Enumerable.Range(0, VoicePcm.Samples)
                    .Select(i => (float)(.5 * Math.Sin(i * .15))).ToArray();
                var packet = VoicePcm.Packet(samples, 1);
                var compact = Speech.Compress(packet);
                var roundtrip = new Speech { muLaw = true, clip = compact }.Playback().clip;
                Expect(compact.Length * 2 == packet.Length && roundtrip.Length == packet.Length &&
                    samples.Select((x,i) => Math.Abs(x - BitConverter.ToInt16(roundtrip, 2*i) / 32768f)).Max() < .02f,
                    "voice bandwidth and sample fidelity");
                var test = new Speech { sender = oldSeat, pos = host.Self.Eye };
                Expect(test.Audible(host.Self) && !test.Audible(host.S.Find(oldSeat)), "voice excludes sender");
                test.pos += System.Numerics.Vector3.UnitY * (VoicePcm.Range + 1);
                Expect(!test.Audible(host.Self), "voice distance includes cave depth");
                int atHost = 0, atAsh = 0, atElm = 0;
                host.speech = x => { if (x.sender == oldSeat && x.clip.SequenceEqual(roundtrip)) atHost++; };
                ash.speech = x => { if (x.sender == host.session.id && x.clip.SequenceEqual(roundtrip)) atAsh++; };
                elm.speech = x => { if (x.clip.SequenceEqual(roundtrip)) atElm++; };
                ash.session.Talk(packet, false);
                Wait(() => atHost == 1 && atElm == 1, "nearby client heard by host and second client");
                var walker = host.S.Find(elmSeat);
                var startPoint = walker.p;
                walker.p = host.session.Land.Point(93, 94);
                Wait(() => M.D(elm.Self.p, startPoint) > 60, "third listener leaves voice radius");
                host.session.Talk(packet, false);
                Wait(() => atAsh == 1, "nearby client hears host");
                walker.p = startPoint;
                Wait(() => M.D(elm.Self.p, startPoint) < 3, "third listener returns");
                Expect(atElm == 1, "distant listener received no voice");
                host.session.Talk(packet, false);
                Wait(() => atAsh == 2 && atElm == 2, "proximity reconnects automatically");
                host.speech = ash.speech = elm.speech = null;
                // Check the actual control link, independent of replaceable snapshots.
                int mark = host.S.serial;
                host.S.Sound(Sfx.step,host.Self.p);
                host.S.Sound(Sfx.axe,host.S.Find(oldSeat).p);
                host.S.Sound(Sfx.gun,host.S.Find(elmSeat).Eye);
                var counts = new int[3];
                var listeners = new[]{host,ash,elm};
                Wait(()=>{
                    for(int i=0;i<listeners.Length;i++)
                        while(listeners[i].session.TakeSound(out var cue))
                            if(cue.id>=mark && cue.id<mark+3)
                            {
                                if(cue.id != mark+counts[i]) throw new Exception("Missing or duplicate co-op sound");
                                counts[i]++;
                            }
                    return counts.All(n=>n==3);
                }, "three seats receive the same ordered footsteps, axe and gun events");
                host.S.clock = host.S.NightEnd - .1f;
                Wait(() => elm.S.day == 2 && ash.S.day == 2, "daybreak replicates through lobby");
                ash.ReturnToBrowser();
                Wait(() => !host.S.Find(oldSeat).online && ash.lobby.rooms.Count == 1, "public disconnect and rediscovery");
                Click(ash, 600, 303);
                Wait(() => ash.Live, "public reconnect");
                Expect(ash.session.id == oldSeat && host.S.players.Count == 3, "scoped reconnect identity");
                ash.ReturnToBrowser();
                elm.ReturnToBrowser();
                host.ReturnToBrowser();
                Click(host, 806, 563);
                Expect(host.page==Page.Confirm,"choose a saved world to host");
                Click(host, 460, 189);
                string code = host.session.code;
                Expect(host.Live && code != Lobby.Public && code.Length == 12, "resume privately with fresh code");
                if (internet) Wait(() => host.lobby.listed, "private discovery ready");
                // Start a fresh list after the previous public host has left.
                elm.ReturnToBrowser();
                Private(ash, code);
                Wait(() => ash.Live, "private invite join");
                Expect(ash.session.id == oldSeat && elm.lobby.rooms.Count == 0, "private room hidden and reserved seat restored");
                Private(elm, (code[0] == 'A' ? "B" : "A") + code.Substring(1));
                Wait(() => elm.page == Page.Join && elm.status.Contains("No reachable"), "wrong code refused", 27);
                Expect(!host.S.Find(elmSeat).online && elm.lobby.rooms.Count == 0, "private lobby remains unlisted");
                elm.invite = "";
                Private(elm, code);
                Wait(() => elm.Live, "second private client after failed attempt");
                host.ReturnToBrowser();
                Wait(() => !elm.Live && !ash.Live && elm.page == Page.Join && ash.page == Page.Join, "host shutdown returns peers to browser");
                Console.WriteLine("Lobby checks passed via " + (transport == "" ? "automatic" : transport));
            }
            finally
            {
                host.Dispose();
                elm.Dispose();
                ash.Dispose();
                Directory.Delete(root, true);
            }
        }
    }
}
