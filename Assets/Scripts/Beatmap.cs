using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class Note
{
    public float time;
    public int lane;
    public bool judged;
}

public static class Beatmap
{
    // One 16-bar original instrumental per stop. Time is measured in sample frames.
    public static AudioClip Instrumental(int index)
    {
        const int rate = 44100;
        double beat = 60.0 / Show.All[index].bpm;
        float[] samples = new float[(int)(rate * beat * 66)];
        var random = new System.Random(812+index);
        int[] roots = {0,-4,-7,-2};
        int[] lead = {12,19,15,22,19,24,15,14};
        double tau = Math.PI*2;
        for (int i=0;i<samples.Length;i++)
        {
            double time=(double)i/rate;
            int n=(int)(time/beat);
            double t=time-n*beat;
            double eighth=t%(beat/2);
            int chord = roots[(n/4)%4];
            double root=55*Math.Pow(2,(chord+index%5)/12.0);
            double noise=random.NextDouble()*2-1;
            double kick=Math.Sin(tau*(49*t+2.6*(1-Math.Exp(-44*t))))*Math.Exp(-14*t);
            double bass=Math.Sin(tau*root*t)*Math.Exp(-2*t)*Math.Min(1,t*30);
            double snare=n%4==2 ? noise*Math.Exp(-22*t) : 0;
            double hat=noise*Math.Exp(-98*eighth);
            double melody=root*2*Math.Pow(2,lead[(n+index)%8]/12.0);
            double bell=Math.Sin(tau*melody*t+.9*Math.Sin(tau*2*melody*t))*Math.Exp(-7*t);
            double pad=0;
            foreach (int semitone in chord==-4 || chord==-2 ? Major : Minor)
                pad+=Math.Sin(tau*root*2*Math.Pow(2,semitone/12.0)*time);
            double mix=.52*kick+.37*bass+.28*snare+.1*hat+.16*bell+.05*pad;
            samples[i]=(float)(Math.Tanh(mix)*Math.Min(1,(beat-t)*150)*Math.Min(1,(samples.Length-i)/(rate*.35)));
        }
        var clip=AudioClip.Create("ПОДШАР • инструментал "+(index+1),samples.Length,1,rate,false);
        clip.SetData(samples,0);
        return clip;
    }

    static readonly int[] Major={0,4,7,11}, Minor={0,3,7,10};

    public static float Period,Phase;
    public static List<Note> Create(AudioClip clip,int level,bool original)
    {
        var notes=new List<Note>();
        float step=60f/Show.All[level].bpm;
        Period=step; Phase=0;
        if (original)
        {
            for (int n=0;n<64;n++)
            {
                Add(notes,n*step,level);
                if (level>=4 && n%4==3 || level>=8 && n%4==1)
                    Add(notes,(n+.5f)*step,level);
            }
            return notes;
        }
        // Positive energy changes in 10 ms windows locate transients in imported tracks.
        int hop=clip.frequency/100;
        int frames=clip.samples/hop;
        float low=0,prev=0;
        float[] energy=new float[frames];
        float[] data=new float[hop*clip.channels*100];
        for (int start=0;start<frames;start+=100)
        {
            if (!clip.GetData(data,start*hop)) throw new InvalidOperationException("Ошибка чтения аудио");
            for (int j=0;j<Math.Min(100,frames-start);j++)
            {
                int count=hop*clip.channels;
                double sum=0;
                for (int k=j*count;k<(j+1)*count;k+=clip.channels)
                {
                    float v=0;
                    for(int ch=0;ch<clip.channels;ch++) v+=data[k+ch];
                    v/=clip.channels;
                    low+=900f/clip.frequency*(v-low);
                    sum+=low*low*3+v*v*.25+2*(v-prev)*(v-prev);
                    prev=v;
                }
                energy[start+j]=(float)Math.Sqrt(sum/hop);
            }
        }
        float dt=(float)hop/clip.frequency;
        var rise=new float[frames];
        for(int i=2;i<frames;i++) rise[i]=Mathf.Max(0,energy[i]-.5f*(energy[i-1]+energy[i-2]));
        // Correlate attacks over several beats, then fit a fractional period and phase.
        float best=0;
        for(int lag=32;lag<=82;lag++)
        {
            float score=0;
            for(int i=lag*4;i<frames;i++) score+=rise[i]*(rise[i-lag]+rise[i-2*lag]*.65f+rise[i-4*lag]*.45f);
            if(score>best){best=score;Period=lag*dt;}
        }
        float rough=Period;
        best=0;
        for(int k=-60;k<=60;k++)
        {
            float p=rough+k*.00025f;
            var bins=new float[Mathf.RoundToInt(p/dt)];
            for(int i=0;i<frames;i++) bins[Mathf.RoundToInt(i*dt/p*bins.Length)%bins.Length]+=rise[i];
            for(int i=0;i<bins.Length;i++)
            {
                float score=bins[i]+.65f*(bins[(i+1)%bins.Length]+bins[(i+bins.Length-1)%bins.Length]);
                if(score>best){best=score;Period=p;Phase=i*p/bins.Length;}
            }
        }
        float avg=0;
        foreach(float v in rise) avg+=v;
        avg/=Math.Max(1,frames);
        for(int n=0;Phase+n*Period*.5f<clip.length;n++)
        {
            int center=Mathf.RoundToInt((Phase+n*Period*.5f)/dt);
            bool off=n%2!=0;
            if(off && level<4) continue;
            int peak=-1;
            float threshold=Mathf.Max(.002f,avg*(off?(level<8?4:2):.5f));
            for(int i=Math.Max(0,center-5);i<Math.Min(frames,center+6);i++)
                if(rise[i]>threshold){threshold=rise[i];peak=i;}
            if(peak<0) continue;
            float when=peak*dt;
            if(notes.Count>0 && when-notes[notes.Count-1].time<.145f) continue;
            Add(notes,when,level);
        }
        Debug.Log("Pulse "+60/Period+" BPM, phase "+Phase);
        if(notes.Count<8) throw new InvalidOperationException("Слишком мало ударов");
        return notes;
    }

    static void Add(List<Note> notes,float time,int level)
    {
        int n=notes.Count;
        int lane=(n*3+n/3+level+n/7)%4;
        if(level==0) lane=1+n%2;
        notes.Add(new Note{time=time,lane=lane});
        if(level>=6 && n%13==9) notes.Add(new Note{time=time,lane=(lane+2)%4});
    }
}
