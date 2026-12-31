namespace TwoTabDJ;

public static class MediaClock
{
    // Two CDP responses arrive sequentially. Compare their positions at a common
    // browser performance timestamp rather than interpreting read latency as beat error.
    public static void Align(params MediaState[] states)
    {
        double latest=states.Select(s=>s.SampledAt).DefaultIfEmpty(0).Max();
        foreach(var s in states)
        {
            s.RawTime=s.Time;double delay=(latest-s.SampledAt)/1000;s.ReadSkewMs=delay*1000;
            if(s.SampledAt<=0||delay<0||delay>.25||s.Paused||s.Ended||s.Seeking||s.Ad||s.Ready<3)continue;
            s.Time=Math.Min(s.Duration,s.Time+delay*s.Rate);s.SampledAt=latest;
        }
    }
}
