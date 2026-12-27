using System.Collections.Generic;
using System.Threading.Tasks;

using BBDown.Core.Entity;

namespace BBDown.Core.Tests;

// 走 HttpStub 驱动 TV playurl 重取链路：确认横屏不带 is_proj、竖屏 480P 会重取
[Collection<HttpStubCollectionDefinition>]
public class ParserTvProjectionTests
{
    private const string LandscapeJson = """
    {
      "code": 0,
      "data": {
        "timelength": 30000,
        "dash": {
          "duration": 30,
          "video": [
            { "id": 64, "codecid": 7, "bandwidth": 1739000, "width": 1272, "height": 720, "frame_rate": "30.000", "base_url": "https://cdn/v64.m4s" }
          ],
          "audio": [
            { "id": 30280, "codecs": "mp4a.40.2", "bandwidth": 192000, "base_url": "https://cdn/a.m4s" }
          ]
        }
      }
    }
    """;

    private const string Portrait480Json = """
    {
      "code": 0,
      "data": {
        "timelength": 30000,
        "dash": {
          "duration": 30,
          "video": [
            { "id": 32, "codecid": 7, "bandwidth": 88533, "width": 480, "height": 852, "frame_rate": "30/1", "base_url": "https://cdn/v32.m4s" }
          ],
          "audio": [
            { "id": 30280, "codecs": "mp4a.40.2", "bandwidth": 192000, "base_url": "https://cdn/a.m4s" }
          ]
        }
      }
    }
    """;

    private const string Portrait1080Json = """
    {
      "code": 0,
      "data": {
        "timelength": 30000,
        "dash": {
          "duration": 30,
          "video": [
            { "id": 80, "codecid": 7, "bandwidth": 334864, "width": 1080, "height": 1920, "frame_rate": "30.000", "base_url": "https://cdn/v80.m4s" }
          ],
          "audio": [
            { "id": 30280, "codecs": "mp4a.40.2", "bandwidth": 192000, "base_url": "https://cdn/a.m4s" }
          ]
        }
      }
    }
    """;

    [Fact]
    public async Task ExtractTracksAsync_TvLandscape_RequestsWithoutProjectionOnce( )
    {
        List<string> requests = [];
        var result = await HttpStub.WithResponder(request =>
        {
            requests.Add(request.RequestUri!.AbsoluteUri);
            return HttpStub.Json(LandscapeJson);
        }, ( ) => ExtractAsync( ));

        Assert.Single(requests);
        Assert.DoesNotContain("is_proj", requests[0]);
        Assert.Contains(result.VideoTracks, v => v.Id == "64");
    }

    [Fact]
    public async Task ExtractTracksAsync_TvPortraitCapped480P_RetriesWithProjection( )
    {
        List<string> requests = [];
        var result = await HttpStub.WithResponder(request =>
        {
            var uri = request.RequestUri!.AbsoluteUri;
            requests.Add(uri);
            return HttpStub.Json(uri.Contains("is_proj=1") ? Portrait1080Json : Portrait480Json);
        }, ( ) => ExtractAsync( ));

        Assert.Equal(2, requests.Count);
        Assert.DoesNotContain("is_proj", requests[0]);
        Assert.Contains("is_proj=1", requests[1]);
        Assert.Contains(result.VideoTracks, v => v.Id == "80");
    }

    private static async Task<ParsedResult> ExtractAsync( )
    {
        return await Parser.ExtractTracksAsync(new ResourceId.Av(170001), "170001", "170001", "", ApiType.Tv, "", AppConfig.Empty);
    }
}
