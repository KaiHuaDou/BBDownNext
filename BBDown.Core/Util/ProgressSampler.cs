using System;
using System.Threading;

namespace BBDown.Core.Util;

// 进度采样器：把下载线程高频的 Report 降频为每 125 毫秒一次的 onSample 回吐（总进度，本周期新增字节数）
// 供 serve / GUI 等控制台之外的观察者获取进度
internal sealed class ProgressSampler : IDisposable
{
    // 每秒 8 次，与 CLI 渲染帧率一致。速度类消费方按此周期把 delta 折算成每秒速率
    public static readonly TimeSpan SampleInterval = TimeSpan.FromMilliseconds(125);

    // 下载线程高频写、定时器线程读，只能通过 Interlocked/Volatile 访问
    private double progressRatio;
    private long downloadedBytes;

    private readonly Lock gate = new( );
    private readonly Timer sampleTimer;
    private readonly Action<double, long> onSample;
    private long lastSampledBytes;
    private bool disposed;

    public ProgressSampler(Action<double, long> onSample)
    {
        this.onSample = onSample;
        sampleTimer = new Timer(_ => Sample( ));
        sampleTimer.Change(SampleInterval, Timeout.InfiniteTimeSpan);
    }

    public void Report(double value)
    {
        Interlocked.Exchange(ref progressRatio, Math.Clamp(value, 0, 1));
    }

    public void Report(double value, long downloaded)
    {
        Report(value);
        Interlocked.Exchange(ref downloadedBytes, downloaded);
    }

    // 无比例场景（如直播没有总量）只报累计字节，ratio 保持 0
    public void Report(long downloaded)
    {
        Interlocked.Exchange(ref downloadedBytes, downloaded);
    }

    // 快照与回调分处锁内外：onSample 由消费方提供，会一路取到 CLI 渲染器的 ConsoleHost.WriteGate
    // 持 gate 回调即构成 AB-BA 死锁的成对条件
    private void Sample( )
    {
        double ratio;
        long delta;
        lock (gate)
        {
            if (disposed)
            {
                return;
            }

            // 只读一次：重复读会把两次读取之间新到的字节记进 lastSampledBytes 却没算进 delta，导致累计值偏少
            var total = Interlocked.Read(ref downloadedBytes);
            delta = Math.Max(total - lastSampledBytes, 0);
            lastSampledBytes = total;
            ratio = Volatile.Read(ref progressRatio);
            sampleTimer.Change(SampleInterval, Timeout.InfiniteTimeSpan);
        }

        onSample(ratio, delta);
    }

    public void Dispose( )
    {
        lock (gate)
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            sampleTimer.Dispose( );
        }
    }
}
