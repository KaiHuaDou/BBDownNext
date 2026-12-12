#pragma warning disable xUnit1051 // 并发用例用内部信号控制放行，取消令牌只用于等待者被取消的断言

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using BBDown.Core.Util;

namespace BBDown.Core.Tests;

// 同一路径的并发调用必须排队：serve 多个任务命中同一 aid 时，工作目录里的封面、轨文件与清理互相踩踏
public class PathLockTests
{
    [Fact]
    public async Task RunAsync_SamePath_Serializes( )
    {
        using var dir = new TempDir( );
        var path = Path.Combine(dir.FullPath, "aid");
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondEntered = false;

        var first = PathLock.RunAsync(path, async ( ) =>
        {
            entered.TrySetResult( );
            await release.Task;
        });

        await entered.Task;
        var second = PathLock.RunAsync(path, ( ) =>
        {
            secondEntered = true;
            return Task.CompletedTask;
        });

        await Task.Delay(50);
        Assert.False(secondEntered);

        release.TrySetResult( );
        await Task.WhenAll(first, second);
        Assert.True(secondEntered);
    }

    // 不同路径不排队：第二段在第一段仍持锁时就能跑完，而不是等它释放
    [Fact]
    public async Task RunAsync_DifferentPaths_RunConcurrently( )
    {
        using var dir = new TempDir( );
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var first = PathLock.RunAsync(Path.Combine(dir.FullPath, "a"), async ( ) =>
        {
            entered.TrySetResult( );
            await release.Task;
        });
        await entered.Task;

        var second = PathLock.RunAsync(Path.Combine(dir.FullPath, "b"), ( ) => Task.CompletedTask);
        await second.WaitAsync(TimeSpan.FromSeconds(5));

        release.TrySetResult( );
        await first;
    }

    // 同一路径的不同写法共用一把锁：相对段与大小写差异不能各开一份
    [Fact]
    public async Task RunAsync_EquivalentPaths_ShareOneLock( )
    {
        using var dir = new TempDir( );
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondEntered = false;

        var first = PathLock.RunAsync(Path.Combine(dir.FullPath, "aid"), async ( ) =>
        {
            entered.TrySetResult( );
            await release.Task;
        });
        await entered.Task;

        var alias = Path.Combine(dir.FullPath, "sub", "..", "aid");
        var second = PathLock.RunAsync(alias, ( ) =>
        {
            secondEntered = true;
            return Task.CompletedTask;
        });

        await Task.Delay(50);
        Assert.False(secondEntered);

        release.TrySetResult( );
        await Task.WhenAll(first, second);
    }

    // 等待期间取消：动作不执行，登记项随等待者一并移除
    [Fact]
    public async Task RunAsync_CancelledWhileWaiting_DoesNotRunAndReleasesRegistration( )
    {
        using var dir = new TempDir( );
        var path = Path.Combine(dir.FullPath, "aid");
        var baseline = PathLock.ActiveCount;
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var first = PathLock.RunAsync(path, async ( ) =>
        {
            entered.TrySetResult( );
            await release.Task;
        });
        await entered.Task;

        var ran = false;
        using var cancellation = new CancellationTokenSource( );
        var second = PathLock.RunAsync(path, ( ) =>
        {
            ran = true;
            return Task.CompletedTask;
        }, cancellation.Token);

        await cancellation.CancelAsync( );
        await Assert.ThrowsAnyAsync<OperationCanceledException>(( ) => second);

        release.TrySetResult( );
        await first;

        Assert.False(ran);
        Assert.Equal(baseline, PathLock.ActiveCount);

        // 锁可继续使用：取消过的路径不留下失效信号量
        await PathLock.RunAsync(path, ( ) => Task.CompletedTask);
        Assert.Equal(baseline, PathLock.ActiveCount);
    }

    [Fact]
    public async Task RunAsync_EmptyPath_UsesSharedPlaceholder( )
    {
        await PathLock.RunAsync("", ( ) => Task.CompletedTask);
        await PathLock.RunAsync("   ", ( ) => Task.CompletedTask);
    }
}
