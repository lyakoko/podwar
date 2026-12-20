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

    public static List<Note> Create(AudioClip clip,int level,bool original)
    {
        var notes=new List<Note>();
        float step=60f/Show.All[level].bpm;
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
        float[] energy=new float[frames];
        float[] data=new float[hop*clip.channels*100];
        for (int start=0;start<frames;start+=100)
        {
            if (!clip.GetData(data,start*hop)) throw new InvalidOperationException("Ошибка чтения аудио");
            for (int j=0;j<Math.Min(100,frames-start);j++)
            {
                int count=hop*clip.channels;
                double sum=0;
                for (int k=j*count;k<(j+1)*count;k++) sum+=data[k]*data[k];
                energy[start+j]=(float)Math.Sqrt(sum/count);
            }
        }
        var peaks=new List<int>();
        float[] rise=new float[frames];
        for (int i=3;i<frames;i++) rise[i]=energy[i]-energy[i-3];
        for (int i=4;i<frames-3;i++)
            if (rise[i]>.009f && rise[i]>=rise[i-1] && rise[i]>rise[i+1]) peaks.Add(i);
        peaks.Sort((a,b)=>rise[b].CompareTo(rise[a]));
        var blocked=new bool[frames];
        int gap=46-level*2;
        foreach(int i in peaks)
        {
            if(blocked[i]) continue;
            Add(notes,i*.01f,level);
            for(int j=Math.Max(0,i-gap);j<Math.Min(frames,i+gap);j++) blocked[j]=true;
        }
        notes.Sort((a,b)=>a.time.CompareTo(b.time));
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
