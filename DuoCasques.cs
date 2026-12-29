// DuoCasques | Windows x64 | .NET Framework 4.8
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyVersion("0.2.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("0.2.0.0")]

sealed class Output {
    public readonly string Name, Id;
    public Output(string name, string id) { Name=name; Id=id; }
    public override string ToString() { return Name; }
}

sealed class Duo : Form {
    Relay audio;
    Thread worker;
    Output main;
    Label source, status, detail, note;
    ComboBox secondary;
    NumericUpDown delay;
    Button toggle, test, refresh;
    Panel level;
    System.Windows.Forms.Timer clock = new System.Windows.Forms.Timer();
    static readonly Color Ink=Color.FromArgb(22,39,59);
    static readonly Color Teal=Color.FromArgb(5,107,99);
    static readonly Color Slate=Color.FromArgb(72,92,112);

    Label Caption(string text,int x,int y,int width,int h,int size,bool bold,Color color) {
        Label label=new Label { Text=text, ForeColor=color, AutoEllipsis=true,
            TextAlign=ContentAlignment.MiddleLeft, UseMnemonic=false,
            Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel) };
        label.SetBounds(x,y,width,h);
        Controls.Add(label);
        return label;
    }

    Button ActionButton(string text,int x,int y,int w,bool primary) {
        Button b=new Button { Text=text, FlatStyle=FlatStyle.Flat,
            BackColor=primary?Teal:Color.FromArgb(225,237,239), ForeColor=primary?Color.White:Ink,
            Cursor=Cursors.Hand, Font=new Font("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel) };
        b.FlatAppearance.BorderSize=0;
        b.SetBounds(x,y,w,42);
        Controls.Add(b);
        return b;
    }

    public Duo(bool preview=false) {
        Text="DuoCasques 0.2.0";
        Font=new Font("Segoe UI",16,GraphicsUnit.Pixel);
        BackColor=Color.FromArgb(247,250,252);
        ForeColor=Ink;
        AutoScaleMode=AutoScaleMode.None;
        FormBorderStyle=FormBorderStyle.FixedSingle;
        StartPosition=FormStartPosition.CenterScreen;
        MaximizeBox=false;
        ClientSize=new Size(604,478);
        Caption("DuoCasques",25,16,315,44,32,true,Ink);
        Caption("STEREO   /   48 kHz",427,21,155,35,15,true,Teal);
        Caption("01    WINDOWS DEFAULT OUTPUT",26,80,404,21,13,true,Slate);
        source=Caption("",25,104,436,30,19,true,Ink);
        refresh=ActionButton("Refresh",465,87,111,false);
        Caption("02    ALSO PLAY THROUGH",26,153,500,20,13,true,Slate);
        secondary=new ComboBox { DropDownStyle=ComboBoxStyle.DropDownList,
            AccessibleName="Second output", DropDownWidth=550 };
        secondary.SetBounds(28,181,548,30);
        Controls.Add(secondary);
        Caption("Extra delay on the second output",25,228,390,30,16,false,Ink);
        delay=new NumericUpDown { Minimum=0, Maximum=400, Increment=5,
            AccessibleName="Extra delay in milliseconds" };
        delay.SetBounds(437,230,101,28);
        Controls.Add(delay);
        Caption("ms",545,227,35,28,15,false,Slate);
        Panel track=new Panel { BackColor=Color.FromArgb(213,226,232) };
        track.SetBounds(28,280,548,5);
        Controls.Add(track);
        level=new Panel { BackColor=Teal, Dock=DockStyle.Left, Width=0 };
        track.Controls.Add(level);
        status=Caption("Ready",25,297,175,28,18,true,Teal);
        detail=Caption("",202,297,378,28,14,false,Slate);
        detail.TextAlign=ContentAlignment.MiddleRight;
        note=Caption("Both listeners will hear all audio on the first output.",25,326,554,47,15,false,Ink);
        toggle=ActionButton("Start sharing",28,383,266,true);
        test=ActionButton("Test both headphones",310,383,266,false);
        test.Enabled=false;
        Caption("Keep this window open or minimized while you watch.",25,433,560,31,14,false,Slate);
        delay.ValueChanged+=delegate { if(audio!=null) audio.delay=(int)delay.Value; };
        secondary.SelectedIndexChanged+=delegate { toggle.Enabled=secondary.SelectedItem!=null; };
        test.Click+=delegate { if(audio!=null && audio.active) Interlocked.Exchange(ref audio.test,1); };
        refresh.Click+=delegate { Scan(); };
        toggle.Click+=delegate {
            if(audio==null) StartSharing();
            else { audio.stop=true; toggle.Enabled=false; test.Enabled=false; }
        };
        clock.Interval=120;
        clock.Tick+=delegate { UpdateState(); };
        if(!preview) Shown+=delegate { Scan(); clock.Start(); };
        FormClosing+=delegate { clock.Stop(); if(audio!=null) { audio.stop=true; worker.Join(900); } };
    }

    void Scan() {
        source.Text="No default output";
        secondary.Items.Clear();
        main=null;
        toggle.Enabled=false;
        status.Text="Choose an output";
        note.Text="All sounds on the first output will be shared. Check both volumes.";
        try {
            List<Output> others=Relay.Enumerate(out main);
            source.Text=main.Name;
            foreach(Output item in others) secondary.Items.Add(item);
            if(others.Count==0) note.Text="Connect another playback device, then select Refresh.";
            else if(others.Count==1) secondary.SelectedIndex=0;
        } catch(Exception) { note.Text="Check Windows sound settings, then select Refresh."; }
    }

    void StartSharing() {
        Output dest=secondary.SelectedItem as Output;
        if(main==null || dest==null || main.Id==dest.Id) return;
        audio=new Relay(main.Id,dest.Id) { delay=(int)delay.Value };
        worker=new Thread(audio.Work) { IsBackground=true, Priority=ThreadPriority.AboveNormal };
        worker.SetApartmentState(ApartmentState.MTA);
        secondary.Enabled=refresh.Enabled=false;
        toggle.Text="Stop sharing";
        worker.Start();
        UpdateState();
    }

    void UpdateState() {
        if(audio==null) return;
        if(!worker.IsAlive) {
            status.Text="Sharing stopped";
            detail.Text="";
            note.Text=audio.stop?"Select Refresh after changing a device.":audio.state;
            test.Enabled=false;
            toggle.Text="Start sharing";
            level.Width=0;
            secondary.Enabled=refresh.Enabled=toggle.Enabled=true;
            audio=null;
            return;
        }
        status.Text=audio.active?"Sharing · Stable":"Connecting...";
        test.Enabled=audio.active && !audio.stop;
        detail.Text=audio.active?audio.queued+" ms   /   Source gaps "+audio.sourceGaps+
            "   /   Refills "+audio.refills+"   /   Resyncs "+audio.resyncs:"";
        level.Width=Math.Min(548,Math.Max(0,audio.level)*12);
        note.Text=audio.result==""?"Both listeners hear all sounds on the first output, including notifications.":audio.result;
    }

    [STAThread] static void Main() {
        bool first;
        using(Mutex gate=new Mutex(true,@"Local\DuoCasques-48k",out first)) {
            if(!first){ MessageBox.Show("DuoCasques is already running."); return; }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Duo());
        }
    }
}

[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDevices {}
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Devices {
    void EnumAudioEndpoints(int flow, int state, out Endpoints devices);
    void GetDefaultAudioEndpoint(int flow, int role, out Endpoint device);
    void GetDevice([MarshalAs(UnmanagedType.LPWStr)]string id, out Endpoint device);
}
[ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Endpoints {
    void Count(out int n);
    void Item(int index, out Endpoint device);
}
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Endpoint {
    void Activate(ref Guid iid, int context, IntPtr args, [MarshalAs(UnmanagedType.IUnknown)] out object value);
    void OpenPropertyStore(int mode, out Properties props);
    void GetId([MarshalAs(UnmanagedType.LPWStr)]out string id);
    void GetState(out int state);
}
[StructLayout(LayoutKind.Sequential)] struct Key { public Guid fmt; public int id; }
[StructLayout(LayoutKind.Explicit, Size=24)] struct Value {
    [FieldOffset(0)] public ushort type;
    [FieldOffset(8)] public IntPtr ptr;
}
[ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Properties {
    void Count(); void At(); void GetValue(ref Key key, out Value v);
}
[ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface AudioClient {
    void Initialize(int mode, uint flags, long duration, long period, IntPtr format, IntPtr session);
    void Size(out int frames); void Latency(out long time); void Padding(out int frames);
    void Supported(); void MixFormat(out IntPtr format); void Period();
    void Start(); void Stop(); void Reset(); void SetEvent();
    void Service(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object obj);
}
[ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Capture {
    void GetBuffer(out IntPtr data, out int frames, out int flags, IntPtr devicePos, IntPtr qpc);
    void ReleaseBuffer(int frames);
    void Next(out int frames);
}
[ComImport, Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Render {
    void GetBuffer(int frames, out IntPtr data);
    void ReleaseBuffer(int frames, int flags);
}

sealed class Stream48 : IDisposable {
    public AudioClient client;
    public Capture input;
    public Render output;
    public int capacity;
    public Stream48(Endpoint device, bool loopback) {
        try { Open(device,loopback); } catch { Dispose(); throw; }
    }
    void Open(Endpoint device, bool loopback) {
        Guid id=typeof(AudioClient).GUID;
        object o;
        device.Activate(ref id,23,IntPtr.Zero,out o);
        client=(AudioClient)o;
        IntPtr f;
        client.MixFormat(out f);
        try {
            int tag=Marshal.ReadInt16(f);
            bool fp=tag==3 || (tag==-2 && Marshal.ReadInt16(f,16)>=22 && Marshal.ReadInt32(f,24)==3);
            if(!fp || Marshal.ReadInt16(f,2)!=2 || Marshal.ReadInt32(f,4)!=48000 ||
                Marshal.ReadInt16(f,12)!=8 || Marshal.ReadInt16(f,14)!=32)
                throw new Exception("Set both outputs to 48 kHz stereo in Windows and close any voice calls.");
            // Request 200 ms of capacity. Only part of it is filled for playback.
            client.Initialize(0,loopback?0x20000u:0u,2000000L,0,f,IntPtr.Zero);
        } finally { Marshal.FreeCoTaskMem(f); }
        client.Size(out capacity);
        id=loopback?typeof(Capture).GUID:typeof(Render).GUID;
        client.Service(ref id,out o);
        if(loopback) input=(Capture)o; else output=(Render)o;
    }
    public void Write(float[] data,int n) {
        IntPtr p;
        output.GetBuffer(n,out p);
        Marshal.Copy(data,0,p,2*n);
        output.ReleaseBuffer(n,0);
    }
    public void Dispose() {
        if(client==null) return;
        try { client.Stop(); } catch(COMException) {}
        if(input!=null) Marshal.ReleaseComObject(input);
        if(output!=null) Marshal.ReleaseComObject(output);
        Marshal.ReleaseComObject(client);
    }
}

// All counts below are stereo frames at 48 kHz. The optional user delay
// stays in the ring buffer and is excluded from the feedback loop.
sealed class StableBuffer {
    const int FramesPerMs=48;
    readonly int ceiling;
    public int Goal { get; private set; }
    double filtered, fraction;

    public StableBuffer(int capacity) {
        if(capacity<=0) throw new ArgumentOutOfRangeException("capacity");
        ceiling=Math.Min(120*FramesPerMs,capacity);
        Goal=Math.Min(70*FramesPerMs,ceiling);
        ResetClock();
    }

    public void ResetClock() {
        filtered=Goal;
        fraction=0;
    }

    public void OnUnderrun() {
        Goal=Math.Min(ceiling,Goal+20*FramesPerMs);
        ResetClock();
    }

    public int SkipExcess(int pending,int padding) {
        int excess=pending+padding-Goal;
        if(pending<=0 || excess<=150*FramesPerMs) return 0;
        ResetClock();
        return Math.Min(pending,excess);
    }

    public int FramesToWrite(int pending,int padding) {
        return Math.Max(0,Math.Min(Math.Min(ceiling-padding,30*FramesPerMs),pending));
    }

    public int Correction(int frames,int pending,int padding) {
        // Smooth clock drift across packets. Limit the rate correction to 0.4%.
        filtered+=(pending+padding-filtered)*Math.Min(1.0,frames/24000.0);
        double rate=Math.Max(-0.004,Math.Min(0.004,(filtered-Goal)/240000.0));
        fraction+=rate*frames;
        int adjust=Math.Min(pending-frames,(int)fraction);
        adjust=Math.Max(-frames/80,adjust);
        fraction=Math.Max(-1.0,Math.Min(1.0,fraction-adjust));
        return adjust;
    }
}

sealed class Relay {
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref Value value);
    [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
    [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);
    [DllImport("avrt.dll",CharSet=CharSet.Unicode)] static extern IntPtr AvSetMmThreadCharacteristics(string task,ref uint index);
    [DllImport("avrt.dll")] static extern bool AvRevertMmThreadCharacteristics(IntPtr handle);
    public volatile bool stop,active;
    public volatile string state="Connecting...", result="";
    public volatile int delay,level,queued,sourceGaps,refills,resyncs;
    public int test;
    static string Name(Endpoint dev) {
        Properties props;
        dev.OpenPropertyStore(0,out props);
        Key key=new Key{fmt=new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),id=14};
        Value v;
        props.GetValue(ref key,out v);
        try { return v.type==31?Marshal.PtrToStringUni(v.ptr):""; }
        finally { PropVariantClear(ref v); Marshal.ReleaseComObject(props); }
    }
    static string Id(Endpoint e){ string s; e.GetId(out s); return s; }
    readonly string source, destination;
    public Relay(string sourceId, string destId) { source=sourceId; destination=destId; }

    public static List<Output> Enumerate(out Output main) {
        Devices devices=(Devices)new MMDevices();
        Endpoints list=null;
        Endpoint primary=null;
        try {
            devices.GetDefaultAudioEndpoint(0,1,out primary);
            main=new Output(Name(primary),Id(primary));
            devices.EnumAudioEndpoints(0,1,out list);
            int count; list.Count(out count);
            List<Output> others=new List<Output>();
            for(int i=0;i<count;i++) {
                Endpoint item;
                list.Item(i,out item);
                try {
                    string id=Id(item);
                    if(id!=main.Id) others.Add(new Output(Name(item),id));
                } finally { Marshal.ReleaseComObject(item); }
            }
            return others;
        } finally {
            if(primary!=null) Marshal.ReleaseComObject(primary);
            if(list!=null) Marshal.ReleaseComObject(list);
            Marshal.ReleaseComObject(devices);
        }
    }

    public void Work() {
        Devices devices=null;
        Endpoint main=null,dest=null;
        try {
            devices=(Devices)new MMDevices();
            devices.GetDefaultAudioEndpoint(0,1,out main);
            if(Id(main)!=source || source==destination)
                throw new Exception("Your default output changed. Refresh and choose a second device.");
            devices.GetDevice(destination,out dest);
            int stateCode;
            dest.GetState(out stateCode);
            if(stateCode!=1) throw new Exception("Reconnect the second device, then select Refresh.");
            using(Stream48 cap=new Stream48(main,true))
            using(Stream48 send=new Stream48(dest,false))
            using(Stream48 tone=new Stream48(main,false)) {
                bool precision=timeBeginPeriod(1)==0;
                IntPtr task=IntPtr.Zero;
                try {
                    uint index=0;
                    task=AvSetMmThreadCharacteristics("Audio",ref index);
                    Pump(cap,send,tone,devices,source);
                } finally {
                    if(task!=IntPtr.Zero) AvRevertMmThreadCharacteristics(task);
                    if(precision) timeEndPeriod(1);
                }
            }
        } catch(COMException ex) {
            state="Windows audio error "+ex.ErrorCode.ToString("X8")+". Check both devices and select Refresh.";
        } catch(Exception ex) { state=ex.Message; }
        finally {
            active=false;
            if(main!=null) Marshal.ReleaseComObject(main);
            if(dest!=null) Marshal.ReleaseComObject(dest);
            if(devices!=null) Marshal.ReleaseComObject(devices);
        }
    }

    // Keep the source clock running during pauses. Test tones pass through the
    // same Windows mix and loopback path as audio from the movie player.
    void Pump(Stream48 cap,Stream48 send,Stream48 tone,Devices devices,string source) {
        const int R=65536, mask=R-1;
        float[] ring=new float[2*R], block=new float[2*Math.Max(send.capacity,cap.capacity)];
        float[] toneData=new float[2*tone.capacity];
        int w=0, read=0, target=delay*48, time=-1, heard=0, last=Environment.TickCount;
        bool started=false,seen=false;
        var buffer=new StableBuffer(send.capacity);
        int lead=Math.Min(4800,tone.capacity);
        tone.Write(toneData,lead);
        cap.client.Start(); tone.client.Start();
        active=true; state="Sharing audio";
        while(!stop) {
            if(unchecked(Environment.TickCount-last)>1200) {
                last=Environment.TickCount;
                Endpoint current; devices.GetDefaultAudioEndpoint(0,1,out current);
                string now=Id(current); Marshal.ReleaseComObject(current);
                if(now!=source) throw new Exception("Default output changed. Select Refresh and start again.");
            }
            if(Interlocked.Exchange(ref test,0)==1) {time=0;heard=0;result="Playing three beeps. Compare the sound in both headphones.";}
            int pad;
            tone.client.Padding(out pad);
            int room=lead-pad;
            if(room>0) {
                Array.Clear(toneData,0,2*room);
                if(time>=0) for(int i=0;i<room;i++,time++) {
                    int t=time-24000;
                    if(t<0||t>=3*48000) continue;
                    int phase=t%48000;
                    if(phase>=14400) continue;
                    double env=Math.Min(1,Math.Min(phase,14400-phase)/700.0);
                    float s=(float)(0.085*env*Math.Sin(2*Math.PI*528*phase/48000.0));
                    toneData[2*i]=toneData[2*i+1]=s;
                }
                tone.Write(toneData,room);
            }
            if(time>4*48000) {result=heard>500?"Signal sent. Check that you heard all three beeps on both devices.":"Little or no signal detected. Check the first output.";time=-1;}
            int n;
            cap.input.Next(out n);
            while(n>0) {
                IntPtr ptr; int flags;
                cap.input.GetBuffer(out ptr,out n,out flags,IntPtr.Zero,IntPtr.Zero);
                if(n<=0) { cap.input.ReleaseBuffer(0); break; }
                try {
                    // WASAPI may mark the very first packet as discontinuous.
                    if(seen && (flags&1)!=0) sourceGaps++;
                    seen=true;
                    if((flags&2)!=0) Array.Clear(block,0,2*n);
                    else Marshal.Copy(ptr,block,0,2*n);
                } finally { cap.input.ReleaseBuffer(n); }
                if(w-read+n>=R) {read=w;resyncs++;buffer.ResetClock();}
                for(int i=0;i<n;i++) {
                    int at=(w++&mask)*2;
                    ring[at]=block[2*i];ring[at+1]=block[2*i+1];
                }
                cap.input.Next(out n);
            }
            // Keep both cursors bounded even after hours of playback.
            if(read>=R) { read-=R; w-=R; }
            int wanted=delay*48;
            if(wanted<target) read+=Math.Min(w-read,target-wanted);
            target=wanted;
            send.client.Padding(out pad);
            int pending=w-read-target;
            // Stop once on starvation, then prime the device again before restarting.
            if(started && pad==0) {
                send.client.Stop();
                started=false;
                refills++;
                buffer.OnUnderrun();
            }
            int skip=buffer.SkipExcess(pending,pad);
            if(skip>0) {read+=skip;pending-=skip;resyncs++;}
            int frames=buffer.FramesToWrite(pending,pad);
            if(frames>0) {
                int adjust=started?buffer.Correction(frames,pending,pad):0;
                float high=0;
                for(int i=0;i<frames;i++) {
                    double pos=i*(frames+adjust)/(double)frames;
                    int a=(int)pos;
                    float frac=(float)(pos-a);
                    int ix=((read+a)&mask)*2,iy=((read+a+1)&mask)*2;
                    for(int ch=0;ch<2;ch++) {
                        float s=ring[ix+ch];
                        if(frac>0 && a+1<pending) s+=(ring[iy+ch]-s)*frac;
                        block[i*2+ch]=s;
                        high=Math.Max(high,Math.Abs(s));
                    }
                }
                send.Write(block,frames);
                read+=frames+adjust;
                if(time>=0 && high>0.001) heard+=frames;
                level=Math.Max((int)(100*high),level-1);
                if(!started && pad+frames>=buffer.Goal) {send.client.Start();started=true;}
            }
            queued=(w-read+pad+frames)/48;
            Thread.Sleep(2);
        }
    }
}
