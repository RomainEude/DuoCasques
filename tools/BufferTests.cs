// Deterministic tests of the production buffer policy. No audio devices required.
using System;

static class BufferTests {
    static void Check(bool ok,string message) {
        if(!ok) throw new Exception(message);
    }

    static void Main() {
        var buffer=new StableBuffer(9600);
        Check(buffer.Goal==3360,"70 ms startup");
        foreach(int goal in new int[]{4320,5280,5760,5760}) {
            buffer.OnUnderrun();
            Check(buffer.Goal==goal,"Adaptive refill");
        }
        Check(buffer.FramesToWrite(-480,0)==0,"Delay must retain source samples");
        Check(buffer.FramesToWrite(9600,5700)==60,"Do not overfill device");
        Check(buffer.FramesToWrite(9600,0)==1440,"Limit write size");
        Check(buffer.SkipExcess(7200,5760)==0,"Tolerate a temporary backlog");
        Check(buffer.SkipExcess(7680,5280+1)==7201,"Catch up to target");
        var small=new StableBuffer(480);
        small.OnUnderrun();
        Check(small.Goal==480 && small.FramesToWrite(960,160)==320,"Small device");
        Check(Simulate(44)==0,"44 ms stalls should fit in the buffer");
        Check(Simulate(160)>0,"Long stalls must trigger recovery");
        foreach(int pending in new int[]{480,12000}) {
            buffer=new StableBuffer(9600);
            int total=0;
            for(int i=0;i<500;i++) {
                int adjust=buffer.Correction(480,pending,480);
                Check(480+adjust<=pending && 480+adjust>0,"Source bounds");
                total+=adjust;
            }
            Check(pending==480?total<0:total>0,"Correct drift in both directions");
        }
        Console.WriteLine("Buffer tests passed.");
    }

    // Simulate one minute, one 10 ms packet per device period and a 2 ms pump.
    static int Simulate(int stallMs) {
        var b=new StableBuffer(9600);
        int pending=0,pad=0,refills=0;
        bool playing=false;
        for(int ms=0;ms<60000;ms+=2) {
            if(ms%10==0) {
                pending+=480;
                if(playing) pad=Math.Max(0,pad-480);
            }
            if(ms%3000>=1300 && ms%3000<1300+stallMs) continue;
            if(playing && pad==0) {playing=false;refills++;b.OnUnderrun();}
            pending-=b.SkipExcess(pending,pad);
            int frames=b.FramesToWrite(pending,pad);
            if(frames>0) {
                int correction=playing?b.Correction(frames,pending,pad):0;
                pending-=frames+correction;
                pad+=frames;
                if(pad>=b.Goal) playing=true;
            }
            Check(pad<=5760 && pending>=0,"Queue bounds");
        }
        Check(playing,"Playback must resume");
        return refills;
    }
}
