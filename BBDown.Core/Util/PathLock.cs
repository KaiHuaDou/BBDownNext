using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace BBDown.Core.Util;

/// <summary>
/// 进程内按路径串行执行。同一路径的并发调用排队，全部退出后不保留登记项
/// 路径按绝对路径规范化，Windows 下大小写不敏感（统一转大写），相对路径与 <c>..</c> 段展开后再比较
/// </summary>
internal static class PathLock
{
    private sealed class Entry : IDisposable
    {
        internal readonly SemaphoreSlim Semaphore = new(1, 1);
        internal int Users;

        public void Dispose( )
        {
            Semaphore.Dispose( );
        }
    }

    private static readonly Dictionary<string, Entry> Entries = [with(StringComparer.Ordinal)];
    private static readonly Lock Gate = new( );

    /// <summary>当前登记的路径数。空闲时应为 0</summary>
    internal static int ActiveCount
    {
        get
        {
            lock (Gate)
            {
                return Entries.Count;
            }
        }
    }

    public static Task RunAsync(string path, Func<Task> action, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        return RunAsync(path, async ( ) =>
        {
            await action( ).ConfigureAwait(false);
            return true;
        }, ct);
    }

    public static async Task<T> RunAsync<T>(string path, Func<Task<T>> action, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        var key = Normalize(path);
        var entry = Acquire(key);
        var taken = false;
        try
        {
            await entry.Semaphore.WaitAsync(ct).ConfigureAwait(false);
            taken = true;
            return await action( ).ConfigureAwait(false);
        }
        finally
        {
            if (taken)
            {
                entry.Semaphore.Release( );
            }

            Release(key, entry);
        }
    }

    // 空路径无法参与 GetFullPath，用固定占位键避免锁机制自身抛错
    private static string Normalize(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return "<empty>";
        }

        var full = Path.GetFullPath(path);
        return OperatingSystem.IsWindows( ) ? full.ToUpperInvariant( ) : full;
    }

    private static Entry Acquire(string key)
    {
        lock (Gate)
        {
            if (!Entries.TryGetValue(key, out var entry))
            {
                entry = new Entry( );
                Entries[key] = entry;
            }

            entry.Users++;
            return entry;
        }
    }

    // 仅在没有其他使用者时移除，避免等待中的调用拿到已弃用的信号量
    private static void Release(string key, Entry entry)
    {
        lock (Gate)
        {
            entry.Users--;
            if (entry.Users <= 0 && Entries.TryGetValue(key, out var current) && ReferenceEquals(current, entry))
            {
                Entries.Remove(key);
                entry.Dispose( );
            }
        }
    }
}
