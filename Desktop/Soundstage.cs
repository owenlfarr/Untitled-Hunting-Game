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
            {
                string name=Path.GetFileNameWithoutExtension(path);
                if(name!="call" && name!="whistle") sounds[name]=Master(path,name);
            }
            sounds["call"]=Whistle(true,73);
            sounds["whistle"]=Whistle(false,17);
            sounds["whistle1"]=Whistle(false,33);
            sounds["whistle2"]=Whistle(false,51);
            game.speech = Voice;
        }
        // Work on the bundled mono PCM clips once at load time. Leave other
        // formats to Raylib and never process microphone packets here.
        static Sound Master(string path,string name)
        {
            var bytes=File.ReadAllBytes(path);
            if(bytes.Length<46 || BitConverter.ToInt32(bytes,16)!=16 ||
               BitConverter.ToInt16(bytes,20)!=1 || BitConverter.ToInt16(bytes,22)!=1 ||
               BitConverter.ToInt16(bytes,34)!=16 || BitConverter.ToInt32(bytes,36)!=0x61746164)
                return LoadSound(path);
            int rate=BitConverter.ToInt32(bytes,24);
            int count=BitConverter.ToInt32(bytes,40)/2;
            if(rate<8000 || count<rate/100 || count>(bytes.Length-44)/2) return LoadSound(path);
            bool bed=name is "grove" or "hollow" or "fire" or "rain" or "water";
            bool heavy=name is "gun" or "thunder" or "timber" or "impact" or "roar";
            float Pole(float hz)=>1-MathF.Exp(-6.283185f*hz/rate);
            float low=Pole(heavy ? 36 : bed ? 78 : 64), body=Pole(650), clarity=Pole(3850);
            float top=Pole(bed ? 5300 : 8100);
            float dc=0, chest=0, mid=0, smooth=0, peak=0;
            double power=0;
            var data=new float[count];
            for(int i=0;i<count;i++)
            {
                float x=BitConverter.ToInt16(bytes,44+i*2)/32768f;
                dc+=low*(x-dc);
                x-=dc;
                chest+=body*(x-chest);
                mid+=clarity*(x-mid);
                // Bring forward contact detail without adding high-end hiss.
                smooth+=top*(x+(bed ? .04f : .29f)*(mid-chest)-smooth);
                float y=smooth;
                if(!bed) y*=Math.Min(1,Math.Min(i*900f/rate,(count-1-i)*63f/rate));
                data[i]=y;
                power+=y*y;
                peak=Math.Max(peak,Math.Abs(y));
            }
            float target=name switch {
                "scream" or "howl" or "chime" or "pulse" => .042f,
                "thunder" or "rasp" or "hiss" or "fracture" => .064f,
                "gun" => .128f, _ => .09f
            };
            float gain=Math.Min(.89f/(peak+.00001f),Math.Min(1.45f,target/(float)Math.Sqrt(power/count+1e-10)));
            // Overlap the ambient tail and head so there is no hard splice.
            int overlap=bed ? Math.Min(count/5,rate/4) : 0;
            for(int i=0;i<overlap;i++)
            {
                float t=M.Ease(i/(float)overlap);
                data[i]=data[count-overlap+i]*MathF.Sqrt(1-t)+data[i]*MathF.Sqrt(t);
            }
            return Clip(data,count-overlap,rate,gain);
        }
        static Sound Clip(float[] data,int count,int rate,float gain)
        {
            using var stream=new MemoryStream(44+count*2);
            using var writer=new BinaryWriter(stream);
            writer.Write(0x46464952); writer.Write(36+count*2); writer.Write(0x45564157);
            writer.Write(0x20746d66); writer.Write(16); writer.Write((short)1); writer.Write((short)1);
            writer.Write(rate); writer.Write(rate*2); writer.Write((short)2); writer.Write((short)16);
            writer.Write(0x61746164); writer.Write(count*2);
            for(int i=0;i<count;i++)
                writer.Write((short)(32767*Math.Clamp(data[i]*gain,-1f,1f)));
            var wave=LoadWaveFromMemory(".wav",stream.ToArray());
            var sound=LoadSoundFromWave(wave);
            UnloadWave(wave);
            return sound;
        }
        static Sound Whistle(bool silbon,int seed)
        {
            const int rate=24000;
            float length=silbon ? 1.96f : seed==17 ? .88f : seed==33 ? 1.24f : 1.06f;
            var data=new float[(int)((length+.33f)*rate)];
            var rng=new Random(seed);
            double phase=0,air=0,slow=0,drift=0;
            for(int i=0;i<length*rate;i++)
            {
                float time=i/(float)rate;
                bool tail=silbon && time>.66f;
                float duration=tail ? length-.66f : silbon ? .52f : length;
                float t=tail ? time-.66f : time;
                float u=M.Sat(t/duration);
                float pressure=M.Ease(M.Sat(t/.085f))*M.Ease(M.Sat((duration-t)/.22f));
                float bend=M.Ease(u);
                double hz=silbon ? tail ? 1620-735*bend : 1020+435*bend :
                    seed==17 ? 1330-325*bend : seed==33 ? 977+290*bend : 1180+155*Math.Sin(4*u);
                double noise=rng.NextDouble()*2-1;
                air+=.54*(noise-air);
                slow+=.16*(air-slow);
                drift+=.003*(noise-drift);
                hz+=drift*105+u*9*Math.Sin(31*t+.9*Math.Sin(8*t))-58*(1-pressure);
                phase+=Math.Tau*hz/rate;
                double lip=Math.Sin(phase)+.041*pressure*Math.Sin(2*phase+.4);
                data[i]=(float)(pressure*(lip*(.83+.09*Math.Sin(12*t)+drift)+
                    (air-slow)*(.085+.25*(1-pressure))));
            }
            // Short, diffuse returns from the trees.
            for(int i=data.Length-1;i>=1231;i--)
                data[i]+=.082f*data[i-1231]+(i>=2759 ? .046f*data[i-2759] : 0)
                    +(i>=5023 ? .024f*data[i-5023] : 0);
            return Clip(data,data.Length,rate,silbon ? .36f : .18f);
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
        readonly Dictionary<Sfx,double> ready=new();
        readonly Dictionary<string,float> beds=new();
        int whistleIndex;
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
            if(ready.TryGetValue(cue.sound,out double nextTime) && now<nextTime) return;
            string key=cue.sound.ToString();
            if(cue.sound==Sfx.whistle)
                key=(whistleIndex++%3) switch { 1=>"whistle1", 2=>"whistle2", _=>"whistle" };
            if(!sounds.TryGetValue(key,out var sample)) return;
            double spacing=cue.sound switch {
                Sfx.thunder=>2.4, Sfx.scream=>1.8, Sfx.howl=>1.5, Sfx.call=>.65,
                Sfx.pulse or Sfx.rasp or Sfx.chime=>.85, Sfx.fracture or Sfx.splash=>.16,
                Sfx.gun or Sfx.step or Sfx.impact=>.018, _=>.065
            };
            ready[cue.sound]=now+spacing;
            volume*=cue.sound switch {
                Sfx.call or Sfx.gun=>1f, Sfx.step=>.72f,
                Sfx.thunder or Sfx.pulse or Sfx.chime=>.46f,
                Sfx.rustle or Sfx.chirp or Sfx.creak or Sfx.breath=>.52f,
                Sfx.whistle=>.81f, _=>.82f
            };
            float pitch=cue.sound==Sfx.step ? .97f+(cue.Pitch-1)*1.45f : cue.Pitch;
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
        public void Update()
        {
            if (!active)
                return;
            var v = game.view;
            FollowCalls();
            SetMasterVolume(game.settings.sound);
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
