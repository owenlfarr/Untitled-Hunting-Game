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
        readonly Dictionary<Sfx,List<Sound>> layers = new Dictionary<Sfx,List<Sound>>();
        readonly List<Sound> talking = new List<Sound>();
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
            foreach (string path in Directory.GetFiles(".", "*.wav"))
                sounds[Path.GetFileNameWithoutExtension(path)] = LoadSound(path);
            if (sounds.Remove("call",out var oldCall)) UnloadSound(oldCall);
            sounds["call"] = SilbonWhistle();
            game.speech = Voice;
        }
        // A breathy two-part slide with a wavering, falling tail.
        static Sound SilbonWhistle()
        {
            const int rate=24000, samples=rate*2;
            using var stream=new MemoryStream();
            using var writer=new BinaryWriter(stream);
            writer.Write(0x46464952);
            writer.Write(36+samples*2);
            writer.Write(0x45564157);
            writer.Write(0x20746d66);
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(rate);
            writer.Write(rate*2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(0x61746164);
            writer.Write(samples*2);
            double phase=0;
            var air=new Random(73);
            for(int i=0;i<samples;i++)
            {
                float t=i/(float)rate;
                bool tail=t>.64f;
                float u=tail ? (t-.64f)/1.36f : t/.53f;
                float envelope=M.Sat(u*12)*M.Sat((1-u)*5);
                double hz=(tail ? 1780-830*u*u : 1030+540*M.Ease(M.Sat(u)))+26*Math.Sin(35*t);
                phase+=2*Math.PI*hz/rate;
                double tone=Math.Sin(phase)+.13*Math.Sin(2*phase)+.045*(air.NextDouble()-.5);
                writer.Write((short)(22000*envelope*tone));
            }
            var wave=LoadWaveFromMemory(".wav",stream.ToArray());
            var sound=LoadSoundFromWave(wave);
            UnloadWave(wave);
            return sound;
        }
        void Voice(Speech clip)
        {
            if (!active || clip.clip == null || clip.clip.Length < 12)
                return;
            using var ms = new MemoryStream();
            using var writer = new BinaryWriter(ms);
            int n = clip.clip.Length;
            writer.Write(0x46464952);
            writer.Write(n + 36);
            writer.Write(0x45564157);
            writer.Write(0x20746d66);
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(12000);
            writer.Write(24000);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(0x61746164);
            writer.Write(n);
            writer.Write(clip.clip);
            Wave w = LoadWaveFromMemory(".wav", ms.ToArray());
            Sound s = LoadSoundFromWave(w);
            UnloadWave(w);
            talking.Add(s);
            float d = Vector3.Distance(clip.pos,game.view.eye);
            Emit(s,clip.pos,clip.echo ? .81f : 1,M.Sat(1-d/49f)/(1+d*.052f));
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
        void PlayCue(Cue cue)
        {
            float volume = cue.Volume(game.view.eye);
            if (volume <= 0 || !sounds.TryGetValue(cue.sound.ToString(),out var sample)) return;
            // Raylib restarts a playing Sound. Aliases share sample memory
            // while giving simultaneous shots or footsteps their own pan.
            if (!layers.TryGetValue(cue.sound,out var pool))
                layers[cue.sound] = pool = new List<Sound>();
            foreach (var channel in pool)
                if (!IsSoundPlaying(channel))
                {
                    Emit(channel,cue.p,cue.Pitch,volume);
                    return;
                }
            if (pool.Count >= 8) return;
            var next = LoadSoundAlias(sample);
            pool.Add(next);
            Emit(next,cue.p,cue.Pitch,volume);
        }
        void Loop(string name, float amount)
        {
            if (!sounds.TryGetValue(name, out var s))
                return;
            SetSoundVolume(s, M.Sat(amount));
            if (!IsSoundPlaying(s))
                PlaySound(s);
        }
        public void Update()
        {
            if (!active)
                return;
            var v = game.view;
            SetMasterVolume(game.settings.sound);
            float volume = game.Live && game.S.silence > 0 ? .035f : .77f;
            Loop("grove", v.light * volume);
            Loop("hollow", (1 - v.light) * volume);
            Loop("rain", game.Live ? v.RainVolume : 0);
            Loop("fire", v.firePower > 0 ? .58f * M.Sat(1 - Vector3.Distance(v.fire, v.eye) / 9) : 0);
            Loop("water", game.Live ? .41f * M.Sat(1 - Math.Abs(game.session.Land.Shore(v.eye.X, v.eye.Z)) / 10) : 0);
            if (game.Live)
                while (game.session.TakeSound(out var cue)) PlayCue(cue);
            for (int i = talking.Count - 1; i >= 0; i--)
                if (!IsSoundPlaying(talking[i]))
                {
                    UnloadSound(talking[i]);
                    talking.RemoveAt(i);
                }
            if (OperatingSystem.IsWindows() && game.voiceDown && (game.session.Remote || game.session.Serving))
            {
                input ??= new Mic();
                input.Read(bytes => game.session.Talk(bytes, game.settings.allowEcho));
            }
            else if (input != null)
            {
                input.Dispose();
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
                foreach (var sound in talking) UnloadSound(sound);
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
        public Mic()
        {
            var f = new Format { tag = 1, channels = 1, rate = 12000, bytes = 24000, align = 2, bits = 16 };
            if (waveInOpen(out h, uint.MaxValue, ref f, IntPtr.Zero, IntPtr.Zero, 0) != 0)
            {
                h = IntPtr.Zero;
                return;
            }
            for (int i = 0; i < headers.Length; i++)
            {
                var p = headers[i] = Marshal.AllocHGlobal((int)size);
                Marshal.StructureToPtr(new Header { data = Marshal.AllocHGlobal(2400), length = 2400 }, p, false);
                waveInPrepareHeader(h, p, size);
                waveInAddBuffer(h, p, size);
            }
            waveInStart(h);
        }
        public void Read(Action<byte[]> onFrame)
        {
            if (h == IntPtr.Zero)
                return;
            var p = headers[j];
            var hdr = Marshal.PtrToStructure<Header>(p);
            if ((hdr.flags & 1) == 0)
                return;
            if (hdr.recorded > 0)
            {
                byte[] data = new byte[hdr.recorded];
                Marshal.Copy(hdr.data, data, 0, data.Length);
                onFrame(data);
            }
            waveInAddBuffer(h, p, size);
            j = (j + 1) % headers.Length;
        }
        public void Dispose()
        {
            if (h == IntPtr.Zero)
                return;
            waveInReset(h);
            foreach (var p in headers)
            {
                waveInUnprepareHeader(h, p, size);
                Marshal.FreeHGlobal(Marshal.PtrToStructure<Header>(p).data);
                Marshal.FreeHGlobal(p);
            }
            waveInClose(h);
            h = IntPtr.Zero;
        }
    }
}
