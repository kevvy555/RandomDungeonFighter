namespace WorldEngine.Streaming;

/// <summary>Owner-thread scheduler for CPU-only builds. Retiring tasks consume worker slots
/// until observed, and never publish. Resident resources are owned by the caller.</summary>
public sealed class ResidencyQueue<TKey,TBuild> : IDisposable where TKey:notnull
{
    private sealed record Pending(Task<TBuild> Task,CancellationTokenSource Cancellation);
    private readonly Dictionary<TKey,Pending> _pending=new();
    private readonly List<Pending> _retiring=[];
    private bool _disposed;
    public int PendingCount=>_pending.Count;
    public int RetiringCount=>_retiring.Count;
    public long Completed {get;private set;}
    public long Cancelled {get;private set;}
    public long Failed {get;private set;}
    public void Tick(IReadOnlyList<TKey> priority,IReadOnlySet<TKey> retained,Func<TKey,bool> ready,
        Func<TKey,CancellationToken,TBuild> build,Action<TKey,TBuild> attach,Action<TKey,Exception> failure,
        int workers,int attaches)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        if(workers<1||attaches<1)throw new ArgumentOutOfRangeException();
        Reap();
        foreach(var key in _pending.Keys.Where(k=>!retained.Contains(k)).ToArray())Retire(key);
        foreach(var pair in _pending.Where(p=>p.Value.Task.IsCompleted).Take(attaches).ToArray())
        {
            _pending.Remove(pair.Key);
            try
            {
                if(pair.Value.Task.IsCanceled){Cancelled++;continue;}
                var result=pair.Value.Task.GetAwaiter().GetResult();
                if(retained.Contains(pair.Key)){attach(pair.Key,result);Completed++;}
            }
            catch(Exception error){Failed++;failure(pair.Key,error);}
            finally{pair.Value.Cancellation.Dispose();}
        }
        foreach(var key in priority)
        {
            if(_pending.Count+_retiring.Count>=workers)break;
            if(!retained.Contains(key)||ready(key)||_pending.ContainsKey(key))continue;
            var cancellation=new CancellationTokenSource();var token=cancellation.Token;
            var captured=key;
            _pending.Add(key,new(Task.Run(()=>build(captured,token),token),cancellation));
        }
    }
    public void CancelAll(){foreach(var key in _pending.Keys.ToArray())Retire(key);}
    public void Reap()
    {
        for(int i=_retiring.Count-1;i>=0;i--)
        {
            var work=_retiring[i];if(!work.Task.IsCompleted)continue;
            if(work.Task.IsFaulted){_ = work.Task.Exception;Failed++;}
            work.Cancellation.Dispose();_retiring.RemoveAt(i);
        }
    }
    private void Retire(TKey key)
    {
        var work=_pending[key];_pending.Remove(key);work.Cancellation.Cancel();_retiring.Add(work);Cancelled++;
    }
    public void Dispose()
    {
        if(_disposed)return;_disposed=true;CancelAll();
        foreach(var work in _retiring)
            _=work.Task.ContinueWith(t=>{_ = t.Exception;work.Cancellation.Dispose();},TaskScheduler.Default);
        _retiring.Clear();
    }
}
