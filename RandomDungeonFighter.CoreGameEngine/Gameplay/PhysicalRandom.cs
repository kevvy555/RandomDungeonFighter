namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Session-owned SplitMix64 stream with explicit state. Used only by
/// physical runtime streams, not existing seeded world generation.</summary>
public sealed class PhysicalRandom(ulong state):Random
{
    public ulong State {get;private set;}=state;
    private ulong NextBits()
    {
        unchecked
        {
            State+=0x9E3779B97F4A7C15UL;
            var z=State;
            z=(z^(z>>30))*0xBF58476D1CE4E5B9UL;
            z=(z^(z>>27))*0x94D049BB133111EBUL;
            return z^(z>>31);
        }
    }
    protected override double Sample()=>(NextBits()>>11)*(1.0/(1UL<<53));
    public override double NextDouble()=>Sample();
    public override int Next()=>Next(int.MaxValue);
    public override int Next(int maxValue)=>Next(0,maxValue);
    public override int Next(int minValue,int maxValue)
    {
        if(minValue>maxValue)throw new ArgumentOutOfRangeException(nameof(minValue));
        var range=(ulong)((long)maxValue-minValue);
        if(range==0)return minValue;
        var threshold=unchecked(0UL-range)%range;
        ulong bits;
        do{bits=NextBits();}while(bits<threshold);
        return (int)(minValue+(long)(bits%range));
    }
    public override void NextBytes(byte[] buffer)=>NextBytes(buffer.AsSpan());
    public override void NextBytes(Span<byte> buffer)
    {
        for(var i=0;i<buffer.Length;i++)buffer[i]=(byte)NextBits();
    }
}
