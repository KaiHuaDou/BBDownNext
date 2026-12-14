namespace BBDown.Core;

/// <summary>
/// B 站接口地址与签名密钥集中表。只放常量，不携带任何请求逻辑
/// 可被 --host / --ep-host / --tv-host 代理的接口在此只登记路径，主机由 <see cref="AppConfig"/> 提供
/// </summary>
public static class BiliApi
{
    /// <summary>
    /// 主站 API host
    /// </summary>
    public const string MainHost = "api.bilibili.com";
    /// <summary>
    /// 登录与账号 API host
    /// </summary>
    public const string PassportHost = "passport.bilibili.com";
    /// <summary>
    /// TV 端 API host，可经 `--tv-host` 代理
    /// </summary>
    public const string TvHost = "api.snm0516.aisee.tv";
    /// <summary>
    /// 国际版 APP API host
    /// </summary>
    public const string IntlAppHost = "api.bilibili.tv";
    /// <summary>
    /// 国际版网页 API host
    /// </summary>
    public const string IntlWebHost = "api.biliintl.com";
    /// <summary>
    /// 直播 API host
    /// </summary>
    public const string LiveApiHost = "api.live.bilibili.com";

    // appkey 与签名密钥必须配对使用，混用会被服务端判为签名错误；TV 用云视听小电视，APP 用手机粉版
    /// <summary>
    /// TV 端 appkey，与 `TvAppSecret` 配对
    /// </summary>
    public const string TvAppKey = "4409e2ce8ffd12b8";
    /// <summary>
    /// TV 端签名密钥
    /// </summary>
    public const string TvAppSecret = "59b43e04ad6965f34319062b478f83dd";
    /// <summary>
    /// APP 端 appkey，与 `PhoneAppSecret` 配对
    /// </summary>
    public const string PhoneAppKey = "783bbb7264451d82";
    /// <summary>
    /// APP 端签名密钥
    /// </summary>
    public const string PhoneAppSecret = "2653583c8873dea268ab9386918b1d65";
    // BiliPlus appkey 体系：intl 通道走第三方代理主机（--host 非主站）时使用，与 TV / APP 密钥互不通用
    /// <summary>
    /// BiliPlus 代理的 appkey，与 TV / APP 密钥不通用
    /// </summary>
    public const string BiliPlusAppKey = "7d089525d3611b1c";
    /// <summary>
    /// BiliPlus 代理的签名密钥
    /// </summary>
    public const string BiliPlusAppSecret = "acd495b248ec528c2eed1e862d393126";

    // 主机可被代理，故只登记路径
    /// <summary>
    /// 网页端 playurl 路径，需 WBI 签名
    /// </summary>
    public const string PlayUrlWebPath = "/x/player/wbi/playurl";
    /// <summary>
    /// 番剧网页端 playurl 路径
    /// </summary>
    public const string PlayUrlPgcPath = "/pgc/player/web/v2/playurl";
    /// <summary>
    /// 番剧网页端 playurl 路径的 v1 版本
    /// </summary>
    public const string PlayUrlPgcV1Path = "/pgc/player/web/playurl";
    /// <summary>
    /// TV 端 playurl 路径
    /// </summary>
    public const string PlayUrlTvPath = "/x/tv/playurl";
    /// <summary>
    /// TV 端番剧 playurl 路径
    /// </summary>
    public const string PlayUrlPgcTvPath = "/pgc/player/api/playurltv";
    /// <summary>
    /// 番剧季信息路径
    /// </summary>
    public const string SeasonPgcPath = "/pgc/view/web/season";
    /// <summary>
    /// 国际版 playurl 路径
    /// </summary>
    public const string IntlPlayUrlPath = "/intl/gateway/v2/ogv/playurl";
    /// <summary>
    /// 国际版 APP 季信息路径
    /// </summary>
    public const string IntlSeasonAppPath = "/intl/gateway/v2/ogv/view/app/season";
    /// <summary>
    /// 国际版网页字幕路径
    /// </summary>
    public const string IntlSubtitleWebPath = "/intl/gateway/web/v2/subtitle";

    // 主机固定的接口
    /// <summary>
    /// 稿件信息
    /// </summary>
    public const string View = $"https://{MainHost}/x/web-interface/view";
    /// <summary>
    /// 稿件信息，需 WBI 签名
    /// </summary>
    public const string ViewWbi = $"https://{MainHost}/x/web-interface/wbi/view";
    /// <summary>
    /// buvid 生成
    /// </summary>
    public const string FingerSpi = $"https://{MainHost}/x/frontend/finger/spi";
    /// <summary>
    /// 登录态与 WBI 密钥
    /// </summary>
    public const string Nav = $"https://{MainHost}/x/web-interface/nav";
    /// <summary>
    /// APP 账号信息
    /// </summary>
    public const string AccountMyInfo = "https://app.bilibili.com/x/v2/account/myinfo";
    /// <summary>
    /// 播放器信息：字幕、章节与充电标记
    /// </summary>
    public const string PlayerWbiV2 = $"https://{MainHost}/x/player/wbi/v2";
    /// <summary>
    /// 网页播放器配置
    /// </summary>
    public const string PlayerSo = $"https://{MainHost}/x/player.so";
    /// <summary>
    /// 边缘节点信息
    /// </summary>
    public const string EdgeInfo = $"https://{MainHost}/x/stein/edgeinfo_v2";
    /// <summary>
    /// 课程季信息
    /// </summary>
    public const string SeasonPugv = $"https://{MainHost}/pugv/view/web/season";
    /// <summary>
    /// 番剧审核信息
    /// </summary>
    public const string ReviewUser = $"https://{MainHost}/pgc/review/user";
    /// <summary>
    /// 收藏夹列表
    /// </summary>
    public const string FavFolderList = $"https://{MainHost}/x/v3/fav/folder/created/list-all";
    /// <summary>
    /// 收藏夹内容
    /// </summary>
    public const string FavResourceList = $"https://{MainHost}/x/v3/fav/resource/list";
    /// <summary>
    /// 合集信息
    /// </summary>
    public const string MediaListInfo = $"https://{MainHost}/x/v1/medialist/info";
    /// <summary>
    /// 合集内容
    /// </summary>
    public const string MediaListResource = $"https://{MainHost}/x/v2/medialist/resource/list";
    /// <summary>
    /// 空间投稿列表，需 WBI 签名
    /// </summary>
    public const string SpaceArcSearch = $"https://{MainHost}/x/space/wbi/arc/search";
    /// <summary>
    /// 图文动态详情
    /// </summary>
    public const string OpusDetail = $"https://{MainHost}/x/polymer/web-dynamic/v1/opus/detail";
    /// <summary>
    /// 专栏正文
    /// </summary>
    public const string ArticleView = $"https://{MainHost}/x/article/view";
    /// <summary>
    /// 评论区主体，需 WBI 签名
    /// </summary>
    public const string ReplyWbiMain = $"https://{MainHost}/x/v2/reply/wbi/main";
    /// <summary>
    /// 楼中楼回复
    /// </summary>
    public const string ReplyReply = $"https://{MainHost}/x/v2/reply/reply";
    /// <summary>
    /// 稍后再看列表
    /// </summary>
    public const string ToviewList = $"https://{MainHost}/x/v2/history/toview";

    // 文集（专栏合集）与空间动态流：动态流需 WBI 签名，见 SpaceListFetcher
    /// <summary>
    /// 文集的文章列表
    /// </summary>
    public const string ReadListArticles = $"https://{MainHost}/x/article/list/web/articles";
    /// <summary>
    /// 空间动态流，需 WBI 签名
    /// </summary>
    public const string SpaceDynamicFeed = $"https://{MainHost}/x/polymer/web-dynamic/v1/feed/space";

    // 音频投稿（music-service 独立域，主机固定不可代理）
    /// <summary>
    /// 空间音频投稿列表
    /// </summary>
    public const string SpaceAudioList = $"https://{MainHost}/audio/music-service/web/song/upper";
    /// <summary>
    /// 音频信息
    /// </summary>
    public const string AudioSongInfo = "https://www.bilibili.com/audio/music-service-c/web/song/info";
    /// <summary>
    /// 音频播放地址
    /// </summary>
    public const string AudioSongUrl = "https://www.bilibili.com/audio/music-service-c/web/url";
    /// <summary>
    /// 音频歌词
    /// </summary>
    public const string AudioLyric = "https://www.bilibili.com/audio/music-service-c/web/song/lyric";

    // 直播（均无需 Cookie 与 WBI 签名）
    /// <summary>
    /// 直播间初始化，短号换真实房间号
    /// </summary>
    public const string LiveRoomInit = $"https://{LiveApiHost}/room/v1/Room/room_init";
    /// <summary>
    /// 直播间基础信息
    /// </summary>
    public const string LiveRoomBaseInfo = $"https://{LiveApiHost}/xlive/web-room/v1/index/getRoomBaseInfo";
    /// <summary>
    /// 直播间流地址
    /// </summary>
    public const string LiveRoomPlayInfo = $"https://{LiveApiHost}/xlive/web-room/v2/index/getRoomPlayInfo";

    // grpc / protobuf 端点
    /// <summary>
    /// APP 端播放地址
    /// </summary>
    public const string GrpcPlayView = "https://grpc.biliapi.net/bilibili.app.playurl.v1.PlayURL/PlayView";
    /// <summary>
    /// 番剧播放地址
    /// </summary>
    public const string GrpcPgcPlayView = "https://app.bilibili.com/bilibili.pgc.gateway.player.v2.PlayURL/PlayView";
    /// <summary>
    /// 弹幕元信息
    /// </summary>
    public const string GrpcDmView = "https://app.biliapi.net/bilibili.community.service.dm.v1.DM/DmView";
    /// <summary>
    /// 按 360 秒分段取全部弹幕
    /// </summary>
    public const string GrpcDmSegMobile = "https://app.biliapi.net/bilibili.community.service.dm.v1.DM/DmSegMobile";

    // 登录
    /// <summary>
    /// WEB 扫码二维码
    /// </summary>
    public const string QrCodeGenerate = "https://passport.bilibili.com/x/passport-login/web/qrcode/generate";
    /// <summary>
    /// WEB 扫码状态轮询
    /// </summary>
    public const string QrCodePoll = "https://passport.bilibili.com/x/passport-login/web/qrcode/poll";
    /// <summary>
    /// TV 扫码二维码
    /// </summary>
    public const string TvQrCodeAuth = "https://passport.snm0516.aisee.tv/x/passport-tv-login/qrcode/auth_code";
    /// <summary>
    /// TV 扫码状态轮询
    /// </summary>
    public const string TvQrCodePoll = "https://passport.bilibili.com/x/passport-tv-login/qrcode/poll";

    // 站点页面
    /// <summary>
    /// 站点根地址
    /// </summary>
    public const string Site = "https://www.bilibili.com";
    /// <summary>
    /// 视频播放页
    /// </summary>
    public const string VideoPage = $"{Site}/video";
    // 播放页主机随 --ep-host 走（镜像站提供同样的路径），故只登记路径
    /// <summary>
    /// 番剧播放页路径，主机随 `--ep-host`
    /// </summary>
    public const string BangumiPlayPath = "/bangumi/play";
    /// <summary>
    /// 课程播放页路径，主机随 `--ep-host`
    /// </summary>
    public const string CheesePlayPath = "/cheese/play";
    /// <summary>
    /// 空间根地址
    /// </summary>
    public const string SpacePage = "https://space.bilibili.com";
    /// <summary>
    /// 番剧详情页
    /// </summary>
    public const string AnimePage = "https://bangumi.bilibili.com/anime";
    /// <summary>
    /// 采样弹幕 XML
    /// </summary>
    public const string DanmakuXml = "https://comment.bilibili.com";
    /// <summary>
    /// 图文动态页
    /// </summary>
    public const string OpusPage = $"{Site}/opus";
    /// <summary>
    /// 专栏页
    /// </summary>
    public const string ReadPage = $"{Site}/read";

    /// <summary>直播站点页。部分 CDN 节点校验 Referer，缺失会直接 403，拉流时必须带。</summary>
    public const string LiveSite = "https://live.bilibili.com";
}
