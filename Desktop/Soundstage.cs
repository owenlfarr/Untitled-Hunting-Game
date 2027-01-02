using System;
using System.IO;
using System.Numerics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Raylib_cs;
using static Raylib_cs.Raylib;
namespace Ridge
{
    public sealed class Soundstage : IDisposable
    {
        readonly Game game;
        readonly Dictionary<string, Sound> sounds = new Dictionary<string, Sound>();
        readonly Dictionary<string,List<Sound>> layers = new Dictionary<string,List<Sound>>();
        readonly VoicePlayback voices = new();
        AudioStream stream;
        bool streaming;
        static volatile VoicePlayback current;
        static float[] stereo;
        bool active; Mic input;
        public Soundstage(Game g, bool silent)
        {
            game = g;
            if (silent)
                return;
            InitAudioDevice();
            active = IsAudioDeviceReady();
            if (!active)
                return;
            // The bank is mastered offline. Load the actual takes, including both whistles.
            foreach (string path in Directory.GetFiles(".", "*.wav"))
                sounds[Path.GetFileNameWithoutExtension(path)] = LoadSound(path);
            game.speech = Voice;
        }
        unsafe void Voice(Speech clip)
        {
            if (!streaming)
            {
                stream = LoadAudioStream(VoicePcm.Rate, 32, 2);
                if (!IsAudioStreamReady(stream)) return;
                current = voices;
                SetAudioStreamCallback(stream, &ReadVoice);
                PlayAudioStream(stream);
                streaming = true;
            }
            voices.Push(clip, game.view.eye, game.view.dir);
        }
        [UnmanagedCallersOnly(CallConvs = new[] { typeof(System.Runtime.CompilerServices.CallConvCdecl) })]
        static unsafe void ReadVoice(void* samples, uint frames)
        {
            int n = (int)frames * 2;
            if (stereo == null || stereo.Length != n) stereo = new float[n];
            var mix = current;
            if (mix != null) mix.Read(stereo, 2, VoicePcm.Rate);
            else Array.Clear(stereo);
            Marshal.Copy(stereo, 0, (IntPtr)samples, n);
        }
        void Emit(Sound s, Vector3 pos, float speed, float vol)
        {
            Vector3 d = pos - game.view.eye;
            var right = M.Safe(Vector3.Cross(Vector3.UnitY, game.view.dir));
            float side = Vector3.Dot(right, M.Safe(d));
            SetSoundVolume(s, vol);
            SetSoundPan(s, .5f - .45f * side);
            SetSoundPitch(s, speed);
            PlaySound(s);
        }
        readonly Dictionary<string,double> ready=new();
        readonly Dictionary<string,float> beds=new();
        readonly Dictionary<string,int> strides=new();
        string Footstep(Vector3 p)
        {
            var land=game.session.Land;
            foreach(var piece in game.S.structures)
                if(Math.Abs(piece.Support(p,p.Y,-10000)-p.Y)<.23f) return "wood";
            if(land.Below(p)) return "stone";
            if(land.HutPad(p.X,p.Z,out var hut,out float edge) && edge<=0) return "wood";
            if(p.Y>=98 || game.S.Weather==Sky.Snow) return "snow";
            if(land.Slope(p.X,p.Z)>.49f) return "stone";
            if(game.S.Wet || land.Shore(p.X,p.Z)<3) return "mud";
            return "step";
        }
        readonly List<(Sound sound,int id)> calls=new();
        void StartCue(Sound channel,Cue cue,float pitch,float volume)
        {
            Emit(channel,cue.p,pitch,volume);
            if(cue.sound!=Sfx.call) return;
            float closest=9;
            int id=-1;
            foreach(var a in game.S.animals)
            {
                if(a.kind!=K.Silbon || a.hp<=0) continue;
                float dist=Vector3.DistanceSquared(cue.p,a.p+Vector3.UnitY*(a.Height*.72f));
                if(dist<closest){closest=dist; id=a.id;}
            }
            if(id>=0) calls.Add((channel,id));
        }
        void FollowCalls()
        {
            for(int i=calls.Count-1;i>=0;i--)
            {
                var call=calls[i];
                if(!IsSoundPlaying(call.sound)){calls.RemoveAt(i); continue;}
                Beast source=null;
                if(game.Live)
                    foreach(var a in game.S.animals)
                        if(a.id==call.id && a.kind==K.Silbon && a.hp>0){source=a; break;}
                if(source==null){StopSound(call.sound); calls.RemoveAt(i); continue;}
                var offset=source.p+Vector3.UnitY*(source.Height*.72f)-game.view.eye;
                SetSoundVolume(call.sound,Cue.WhistleGain(offset.Length()));
                var right=M.Safe(Vector3.Cross(Vector3.UnitY,game.view.dir));
                SetSoundPan(call.sound,.5f-.45f*Vector3.Dot(right,M.Safe(offset)));
            }
        }
        void PlayCue(Cue cue)
        {
            float volume = cue.Volume(game.view.eye);
            if (volume<=0) return;
            double now=GetTime();
            string key=cue.sound.ToString();
            if(cue.falseSeam) key="voiceFalseSeam";
            else if(cue.voiceKind>=K.Hollow && cue.voiceKind<=K.Hidebehind && cue.voiceKind!=K.Silbon)
                key="voice"+cue.voiceKind;
            if(!sounds.ContainsKey(key)) key=cue.sound.ToString();
            if(ready.TryGetValue(key,out double nextTime) && now<nextTime) return;
            string group=key;
            if(cue.sound==Sfx.step)
            {
                string surface=Footstep(cue.p);
                strides.TryGetValue(surface,out int index);
                string take=index==0 ? surface : surface+(index+1);
                strides[surface]=(index+1)%4;
                if(sounds.ContainsKey(take)) key=take;
            }
            if(!sounds.TryGetValue(key,out var sample)) return;
            double spacing=cue.sound switch {
                Sfx.thunder=>2.4, Sfx.scream=>1.8, Sfx.howl=>1.5, Sfx.call=>.65,
                Sfx.pulse or Sfx.rasp or Sfx.chime=>.85, Sfx.fracture or Sfx.splash=>.16,
                Sfx.gun or Sfx.step or Sfx.impact=>.018, _=>.065
            };
            ready[group]=now+spacing;
            volume*=cue.sound switch {
                Sfx.call or Sfx.gun=>1f, Sfx.step=>.72f,
                Sfx.thunder or Sfx.pulse or Sfx.chime=>.46f,
                Sfx.rustle or Sfx.chirp or Sfx.creak or Sfx.breath=>.52f,
                Sfx.whistle=>.81f, _=>.82f
            };
            float pitch=cue.sound==Sfx.step ? 1+(cue.Pitch-1)*.65f : cue.Pitch;
            // Raylib restarts a playing Sound. Aliases share sample memory
            // while giving simultaneous shots or footsteps their own pan.
            if (!layers.TryGetValue(key,out var pool))
                layers[key] = pool = new List<Sound>();
            foreach (var channel in pool)
                if (!IsSoundPlaying(channel))
                {
                    StartCue(channel,cue,pitch,volume);
                    return;
                }
            if (pool.Count >= 4) return;
            var next = LoadSoundAlias(sample);
            pool.Add(next);
            StartCue(next,cue,pitch,volume);
        }
        void Loop(string name, float amount)
        {
            if (!sounds.TryGetValue(name, out var s))
                return;
            beds.TryGetValue(name,out float current);
            float fade=1-MathF.Exp(-Math.Min(GetFrameTime(),.1f)*(amount>current ? 2.5f : 4f));
            current+=(M.Sat(amount)-current)*fade;
            beds[name]=current;
            SetSoundVolume(s,current);
            if(current<.0001f) return;
            if (!IsSoundPlaying(s))
                PlaySound(s);
        }
        bool nightPlaying;
        void MenuMusic()
        {
            if(!sounds.TryGetValue("ridgeDay",out var day) || !sounds.TryGetValue("ridgeNight",out var sting))return;
            if(!game.TitleScore)
            {
                if(IsSoundPlaying(day))StopSound(day);
                if(IsSoundPlaying(sting))StopSound(sting);
                nightPlaying=false;
                return;
            }
            SetSoundVolume(day,.32f*(1-.97f*game.NightReveal));
            if(!IsSoundPlaying(day))PlaySound(day);
            bool night=game.NightReveal>.05f;
            if(night && !nightPlaying)
            {
                SetSoundVolume(sting,.39f);
                PlaySound(sting);
            }
            nightPlaying=night;
        }
        public void Update()
        {
            if (!active)
                return;
            var v = game.view;
            FollowCalls();
            SetMasterVolume(game.settings.sound);
            MenuMusic();
            float rain=game.Live ? v.RainVolume : 0;
            float outside=game.Live && game.S.silence>0 ? .04f :
                game.Live && game.Self.sheltered ? .24f : .66f;
            outside*=1-2.5f*M.Sat(rain);
            Loop("grove", v.light*outside);
            Loop("hollow", (1-v.light)*outside);
            Loop("rain", rain*.78f);
            Loop("fire", game.Live ? .34f*v.HearthVolume : 0);
            Loop("water", game.Live ? .29f*M.Sat(1-Math.Abs(game.session.Land.Shore(v.eye.X,v.eye.Z))/10) : 0);
            if (game.Live)
                while (game.session.TakeSound(out var cue)) PlayCue(cue);
            if (streaming && (!game.VoiceParty || game.settings.mute)) voices.Clear();
            if (game.voiceDown && game.VoiceParty && game.Captured && IsWindowFocused())
            {
                if (!OperatingSystem.IsWindows()) { game.micError = "MIC / WINDOWS ONLY"; return; }
                input ??= new Mic();
                input.Read(bytes => game.session.Talk(bytes, game.settings.allowEcho));
                game.micActive = input.Ready;
                game.micError = input.Ready ? null : "CHECK MIC ACCESS";
            }
            else
            {
                game.micActive = false;
                input?.Dispose();
                input = null;
            }
        }
        public void Dispose()
        {
            input?.Dispose();
            if (active)
            {
                foreach (var pool in layers.Values)
                    foreach (var channel in pool) UnloadSoundAlias(channel);
                foreach (var sound in sounds.Values) UnloadSound(sound);
                if (streaming)
                {
                    StopAudioStream(stream);
                    UnloadAudioStream(stream);
                    current = null;
                }
                CloseAudioDevice();
            }
        }
    }
    // Windows push-to-talk capture. Audio is polled and packetized in memory only.
    sealed class Mic : IDisposable
    {
        [StructLayout(LayoutKind.Sequential, Pack = 2)]
        struct Format
        {
            public ushort tag, channels; public uint rate, bytes; public ushort align, bits, extra;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct Header
        {
            public IntPtr data; public uint length, recorded; public UIntPtr user; public uint flags, loops; public IntPtr next; public UIntPtr reserved;
        }
        [DllImport("winmm.dll")] static extern uint waveInOpen(out IntPtr h, uint device, ref Format format, IntPtr callback, IntPtr instance, uint flags);
        [DllImport("winmm.dll")] static extern uint waveInPrepareHeader(IntPtr h, IntPtr hdr, uint n);
        [DllImport("winmm.dll")] static extern uint waveInUnprepareHeader(IntPtr h, IntPtr hdr, uint n);
        [DllImport("winmm.dll")] static extern uint waveInAddBuffer(IntPtr h, IntPtr hdr, uint n);
        [DllImport("winmm.dll")] static extern uint waveInStart(IntPtr h);
        [DllImport("winmm.dll")] static extern uint waveInReset(IntPtr h);
        [DllImport("winmm.dll")] static extern uint waveInClose(IntPtr h);
        IntPtr h; readonly IntPtr[] headers = new IntPtr[4]; readonly uint size = (uint)Marshal.SizeOf<Header>(); int j;
        float[] raw;
        short[] pcm;
        int channels;
        public bool Ready => h != IntPtr.Zero;
        public Mic()
        {
            foreach (int count in new[] { 1, 2 })
            foreach (int rate in new[] { 48000, 44100, 16000, VoicePcm.Rate })
            {
                var f = new Format { tag = 1, channels = (ushort)count, rate = (uint)rate,
                    bytes = (uint)(rate * count * 2), align = (ushort)(count * 2), bits = 16 };
                if (waveInOpen(out var handle, uint.MaxValue, ref f, IntPtr.Zero, IntPtr.Zero, 0) != 0) continue;
                h = handle;
                channels = count;
                int n = rate * count / 25;
                raw = new float[n];
                pcm = new short[n];
                for (int i = 0; i < headers.Length; i++)
                {
                    var p = headers[i] = Marshal.AllocHGlobal((int)size);
                    Marshal.StructureToPtr(new Header { data = Marshal.AllocHGlobal(n * 2), length = (uint)(n * 2) }, p, false);
                    if (waveInPrepareHeader(h, p, size) != 0 || waveInAddBuffer(h, p, size) != 0)
                    {
                        Dispose();
                        return;
                    }
                }
                if (waveInStart(h) != 0) Dispose();
                return;
            }
        }
        public void Read(Action<byte[]> onFrame)
        {
            if (!Ready) return;
            for (int i = 0; i < headers.Length; i++)
            {
                var p = headers[j];
                var hdr = Marshal.PtrToStructure<Header>(p);
                if ((hdr.flags & 1) == 0) break;
                if (hdr.recorded == hdr.length)
                {
                    Marshal.Copy(hdr.data, pcm, 0, pcm.Length);
                    for (int k = 0; k < pcm.Length; k++) raw[k] = pcm[k] / 32768f;
                    onFrame(VoicePcm.Packet(raw, channels));
                }
                if (waveInAddBuffer(h, p, size) != 0) { Dispose(); break; }
                j = (j + 1) % headers.Length;
            }
        }
        public void Dispose()
        {
            if (!Ready) return;
            waveInReset(h);
            foreach (var p in headers)
            {
                if (p == IntPtr.Zero) continue;
                waveInUnprepareHeader(h, p, size);
                Marshal.FreeHGlobal(Marshal.PtrToStructure<Header>(p).data);
                Marshal.FreeHGlobal(p);
            }
            waveInClose(h);
            h = IntPtr.Zero;
        }
    }
}
