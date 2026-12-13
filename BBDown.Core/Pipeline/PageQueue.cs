using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using BBDown.Core.Download;
using BBDown.Core.Entity;
using BBDown.Core.Media;
using BBDown.Core.Util;

using static BBDown.Core.Logger;

namespace BBDown.Core.Pipeline;

internal static class PageQueue
{
    public static async Task RunAsync(DownloadRequest myOption, RunConfig runConfig, FetchResult fetch, PipelineSink sink = default, CancellationToken ct = default)
    {
        var vInfo = fetch.VInfo;
        var pagesInfo = vInfo.PagesInfo;
        List<string>? selectedPages;
        if (myOption.InteractivePages)
        {
            if (!string.IsNullOrWhiteSpace(myOption.Pages))
            {
                LogWarn("已同时指定 --interactive-pages 与 --pages，以交互选择为准。");
            }

            selectedPages = await PageSelect.ResolveInteractiveAsync(vInfo, ct);
        }
        else
        {
            selectedPages = PageSelect.Resolve(myOption, vInfo, runConfig.Input);
        }

        Log($"共计 {pagesInfo.Count} 个分 P，已选择：" + (selectedPages == null ? "ALL" : FormatSelected(selectedPages)));
        var totalPages = pagesInfo.Count;

        if (selectedPages != null)
        {
            // 逐页对选中列表做线性扫描是 O(分 P 数 × 选中数)；转 Ordinal 集合后为 O(1)，展示顺序仍由上面的列表决定
            var selected = new HashSet<string>(selectedPages, StringComparer.Ordinal);
            pagesInfo = [.. pagesInfo.Where(p => selected.Contains(p.Index.ToString( )))];
            if (pagesInfo.Count == 0)
            {
                LogWarn("未匹配到任何分 P（收藏夹可能为空或指定的分 P 不存在），跳过下载。");
                return;
            }
        }

        var savePathFormat = SavePath.Resolve(myOption, totalPages, vInfo.IsBangumi, vInfo.IsBangumiEnd);

        // 一次性组装不可变上下文：启动参数（RunConfig）+ 解析结果（FetchResult）+ 保存路径模板
        var ctx = new WorkContext(runConfig, fetch, savePathFormat);

        // 评论区按 aid 绑定，与 cid / 分 P 无关；多 P 同 aid 只抓一次
        var commentedAids = new HashSet<string>(StringComparer.Ordinal);

        var isFirstPage = true;
        var errors = await RunPagesAsync(pagesInfo, myOption.StopOnError, (p, token) =>
        {
            Log($"开始解析 P{p.Index}：{p.Aid}...（{p.Index} / {totalPages}）");
            var first = isFirstPage;
            isFirstPage = false;
            // serve 并发任务可能同时处理同一 aid：该目录下的封面、轨文件与目录清理都按 aid 共享
            return PathLock.RunAsync(ctx.AidDir(p.Aid),
                ( ) => RunSinglePageAsync(p, myOption, ctx, pagesInfo, sink, commentedAids, first, token), token);
        }, ct);

        if (errors.Count > 0)
        {
            var previews = errors.Where(e => e.Error is ChargedPreviewException).ToList( );
            var failures = errors.Where(e => e.Error is not ChargedPreviewException).ToList( );
            if (previews.Count > 0)
            {
                LogWarn($"以下分 P 为充电专属试看片段，已跳过：{FormatPages(previews)}");
            }

            if (failures.Count > 0)
            {
                LogError($"以下分 P 下载失败：{FormatPages(failures)}");
            }

            // 带上数量摘要：内层异常详情由上层 MapExitCode 展开打印
            throw new AggregateException($"{errors.Count} 个分 P 未成功", errors.Select(e => e.Error));
        }

        Log("任务完成");
    }

    // 单个分 P 的完整执行：评论 → 分 P 间隔 → 归档检查 → 下载 → 归档写回
    // isFirstPage 由调用方显式传入：首个分 P 与评论下载都不参与 --delay-per-page 等待
    private static async Task RunSinglePageAsync(Page p, DownloadRequest myOption, WorkContext ctx, List<Page> pagesInfo, PipelineSink sink, HashSet<string> commentedAids, bool isFirstPage, CancellationToken token)
    {
        // 评论区关闭也能立刻反馈，视频下载失败也不丢评论；放在视频下载之前。--info-only 仅解析不产出评论
        // o/O 只是开关，评论数量走 --comments-count：两者都满足才真正抓取
        // 评论抓取失败只告警，绝不连带中断本分 P 的视频下载（CommentFetcher 对站点侧错误已内部降级
        // 能抛到这里的只有网络层异常；隔离以免「评论抖动 → 视频没下」）
        if (ctx.Run.Content.HasAny(DownloadContent.Comments | DownloadContent.FullComments)
            && ctx.Run.CommentCount > 0 && !myOption.OnlyShowInfo && commentedAids.Add(p.Aid))
        {
            try
            {
                // 评论非必要项：独立重试，耗尽仅告警跳过（不影响视频下载）
                await RetryUtil.RetryAsync(
                    async ( ) => await CommentDownload.RunAsync(ctx, PageDownload.BuildPageContext(p, ctx, pagesInfo), sink, token),
                    myOption.MaxRetry, "评论", token, ex => PageDownload.ShouldRetry(ex, token));
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogWarn($"评论下载失败（不影响视频下载）：{ex.Message}");
            }
        }

        // --delay-per-page 是分 P 间隔：首个分 P 与评论下载都不参与等待
        if (!isFirstPage && ctx.Run.Delay > 0)
        {
            Log($"停顿 {ctx.Run.Delay} 秒...");
            await Task.Delay(ctx.Run.Delay * 1000, token);
        }

        if (myOption.SaveArchivesToFile && ArchiveLog.CheckArchive(p.Aid, p.Cid))
        {
            Log($"已下载过（aid：{p.Aid} / cid：{p.Cid}），跳过下载...");
            return;
        }

        var outcome = await PageDownload.RunAsync(p, myOption, ctx, pagesInfo, sink, token);

        // 只有完整成功（含混流）才记归档；半截失败/中止不应标记为已下载
        // 试看片段同样不记，否则用户日后拿到充电权限重跑会被 CheckArchive 静默跳过
        if (myOption.SaveArchivesToFile && !outcome.NoProduct && !outcome.Preview && !string.IsNullOrWhiteSpace(outcome.SavePath))
        {
            ArchiveLog.SaveArchive(p.Aid, p.Cid, outcome.SavePath);
        }
    }

    // 展示用：失败列表可达数万项（收藏夹全失败），只列前若干项，避免生成 MB 级日志行
    internal static string FormatPages(List<(Page Page, Exception Error)> items)
    {
        return Utils.FormatBounded(items.Select(e => $"P{e.Page.Index}（{e.Page.Aid}）"), ", ", 20);
    }

    // 展示用：选中列表（含区间展开）可能极长，只列前若干项，完整列表由后续下载逻辑消费
    private static string FormatSelected(List<string> selectedPages)
    {
        const int maxShown = 64;
        var shown = string.Join(',', selectedPages.Take(maxShown));
        return selectedPages.Count > maxShown ? shown + $"...（共 {selectedPages.Count} 项）" : shown;
    }

    /// <summary>
    /// 逐个跑分 P 并收集失败：默认（stopOnError=false）遇到异常继续下一个，末尾一并返回
    /// stopOnError=true 时第一个异常即停。Ctrl+C 的 OperationCanceledException 不被吞，直接上抛
    /// 具体的延迟、归档校验、下载逻辑都在传入的委托里，本函数只负责"跑 + 聚合失败"
    /// </summary>
    internal static async Task<List<(Page Page, Exception Error)>> RunPagesAsync(
        IReadOnlyList<Page> pages, bool stopOnError,
        Func<Page, CancellationToken, Task> run, CancellationToken ct)
    {
        var errors = new List<(Page, Exception)>( );
        foreach (var page in pages)
        {
            try
            {
                await run(page, ct);
            }
            // 仅当用户真的取消（ct 已请求取消）时才上抛；HttpClient 超时等瞬态故障被包装成
            // OperationCanceledException 但 ct 未取消，应落入普通错误分支继续下载其余分 P
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                errors.Add((page, ex));
                if (stopOnError)
                {
                    break;
                }
            }
        }

        return errors;
    }
}
