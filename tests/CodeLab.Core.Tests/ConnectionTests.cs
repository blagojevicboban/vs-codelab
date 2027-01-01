// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CodeLab.Core;
using Newtonsoft.Json.Linq;
using Xunit;

namespace CodeLab.Core.Tests;

public class ConnectionTests
{
    [Fact]
    public void PkceFollowsTheRfcExample() =>
        Assert.Equal("E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM", new Pkce("dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk").Challenge);

    [Fact]
    public void PkceIsRandomAndHasTheLengthMoodleTakes()
    {
        Assert.NotEqual(new Pkce().Verifier, new Pkce().Verifier);
        Assert.Matches("^[A-Za-z0-9_-]{43}$", new Pkce().Challenge);
    }

    [Fact]
    public void FingerprintChangesWithTheCode()
    {
        static string Of(params ProjectFile[] files)
        {
            var project = new CollectedProject();
            project.Files.AddRange(files);
            return project.Fingerprint;
        }
        Assert.Equal(Of(new ProjectFile("a.cs", "1")), Of(new ProjectFile("a.cs", "1")));
        Assert.NotEqual(Of(new ProjectFile("a.cs", "1")), Of(new ProjectFile("a.cs", "2")));
        Assert.NotEqual(Of(new ProjectFile("a.cs", "1")), Of(new ProjectFile("b.cs", "1")));
        Assert.NotEqual("", Of());
    }

    [Theory]
    [InlineData("codelab-vs://open?site=https%3A%2F%2Fa.rs%2Fmoodle&cm=12&user=7", "https://a.rs/moodle")]
    [InlineData("codelab-vs://open/?site=http%3A%2F%2Flocalhost&cm=12&user=7", "http://localhost")]
    [InlineData("CODELAB-VS://OPEN?user=7&cm=12&site=https://a.rs", "https://a.rs")]
    public void LinkNamesAnAssignment(string text, string site)
    {
        var link = OpenLink.Parse(text);
        Assert.Equal((site, 12, 7), (link.Site, link.CmId, link.UserId));
        Assert.True(link.IsOf(new Account { Site = site, UserId = 7 }));
        Assert.False(link.IsOf(new Account { Site = site, UserId = 8 }));
        Assert.False(link.IsOf(new Account { Site = "https://b.rs", UserId = 7 }));
    }

    [Fact]
    public void LinkOfATeacherNamesAStudent()
    {
        var link = OpenLink.Parse("codelab-vs://grade?site=https%3A%2F%2Fa.rs&cm=12&user=7&student=30");
        Assert.Equal((12, 7, 30), (link.CmId, link.UserId, link.StudentId));
        Assert.Equal(0, OpenLink.Parse("codelab-vs://open?site=https://a.rs&cm=12&user=7&student=30").StudentId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("codelab-vs://grade?site=https://a.rs&cm=12&user=7")]
    [InlineData("codelab-vs://grade?site=https://a.rs&cm=12&user=7&student=0")]
    [InlineData("https://a.rs")]
    [InlineData("codelab-vs://run?site=https://a.rs&cm=12&user=7")]
    [InlineData("codelab-vs://open?site=https://a.rs&cm=12")]
    [InlineData("codelab-vs://open?site=https://a.rs&cm=-1&user=7")]
    [InlineData("codelab-vs://open?site=https://a.rs&cm=1,2&user=7")]
    [InlineData("codelab-vs://open?cm=12&user=7")]
    [InlineData("codelab-vs://open?site=http://a.rs&cm=12&user=7")]
    [InlineData("codelab-vs://open?site=file:///c:/x&cm=12&user=7")]
    [InlineData("codelab-vs://open?site=https://a.rs&cm=12&user=7\" /command \"x")]
    public void OtherLinksAreRefused(string text) => Assert.Throws<CodeLabException>(() => OpenLink.Parse(text));

    [Theory]
    [InlineData(" moodle.tsp.edu.rs/ ", "https://moodle.tsp.edu.rs")]
    [InlineData("https://a.rs/moodle/", "https://a.rs/moodle")]
    [InlineData("https://a.rs/moodle?x=1#y", "https://a.rs/moodle")]
    [InlineData("http://localhost/moodle", "http://localhost/moodle")]
    [InlineData("http://127.0.0.1:8080", "http://127.0.0.1:8080")]
    public void AddressIsNormalized(string typed, string expected) => Assert.Equal(expected, SiteUrl.Normalize(typed));

    [Theory]
    [InlineData("http://moodle.tsp.edu.rs")]
    [InlineData("file:///c:/x")]
    [InlineData("https://user:pw@a.rs")]
    [InlineData("")]
    [InlineData("https://")]
    public void OtherAddressesAreRefused(string typed) => Assert.Throws<CodeLabException>(() => SiteUrl.Normalize(typed));

    [Fact]
    public async Task ListenerTakesOnlyTheRightState()
    {
        using var listener = new LoopbackListener();
        using var http = new HttpClient();
        var wait = listener.WaitForCodeAsync("abc", CancellationToken.None);
        var address = $"http://127.0.0.1:{listener.Port}";
        foreach (var path in new[] { "/favicon.ico", "/callback?code=evil&state=other", "/callback?state=abc", "/callback?code=evil" })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await http.GetAsync(address + path)).StatusCode);
        }
        Assert.False(wait.IsCompleted);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync(address + "/callback?code=good&state=abc")).StatusCode);
        Assert.Equal("good", await wait);
    }

    [Fact]
    public async Task ListenerCanBeCancelled()
    {
        using var listener = new LoopbackListener();
        using var cancel = new CancellationTokenSource(100);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => listener.WaitForCodeAsync("abc", cancel.Token));
    }

    [Fact]
    public async Task ClientSendsLargeFilesAndReadsTheAnswer()
    {
        using var site = new FakeSite("""{"done":true,"message":"","cmid":7,"lastmodified":99,"status":"submitted"}""");
        var text = new string('č', 40000) + "&=+%";
        var result = await new MoodleClient(site.Address, "secret").SubmitAsync(7, new[] { new ProjectFile("Program.cs", text) }, 5, true, false);
        Assert.True(result.Done);
        Assert.Equal(99, result.LastModified);
        var sent = System.Web.HttpUtility.ParseQueryString(site.Body);
        Assert.Equal("secret", sent["wstoken"]);
        Assert.Equal("assignsubmission_codelab_ide_submit", sent["wsfunction"]);
        Assert.Equal(new[] { "7", "5", "1", "0" }, new[] { sent["cmid"], sent["lastmodified"], sent["final"], sent["acceptstatement"] });
        Assert.Equal(text, (string?)JArray.Parse(sent["files"]!)[0]["text"]);
    }

    [Theory]
    [InlineData("""{"exception":"x","errorcode":"invalidtoken","message":"Invalid token"}""", true)]
    [InlineData("""{"exception":"x","errorcode":"erroride","message":"Not here"}""", false)]
    [InlineData("<html>not json</html>", false)]
    public async Task ErrorsOfTheSiteAreErrors(string answer, bool signIn)
    {
        using var site = new FakeSite(answer);
        var error = await Assert.ThrowsAsync<CodeLabException>(() => new MoodleClient(site.Address, "t").GetSiteInfoAsync());
        Assert.Equal(signIn, error.NeedsSignIn);
    }

    [Fact]
    public async Task CommentsAreRead()
    {
        using var site = new FakeSite("""{"comments":[{"id":1,"filename":"Form1.cs","line":3,"comment":"Zašto?","teacher":"Ana","time":"danas"}]}""");
        var comment = Assert.Single(await new MoodleClient(site.Address, "t").MyCommentsAsync(7));
        Assert.Equal(("Form1.cs", 3, "Zašto?", "Ana"), (comment.FileName, comment.Line, comment.Text, comment.Teacher));
        Assert.Contains("wsfunction=assignsubmission_codelab_ide_my_comments", site.Body);
    }

    [Fact]
    public async Task TeacherReadsProjectsAndComments()
    {
        using var list = new FakeSite("""{"submissions":[{"userid":31,"fullname":"Ana","status":"submitted","lastmodified":50,"testspassed":1,"teststotal":2,"grade":"","tograde":true,"comments":3}]}""");
        var one = Assert.Single(await new MoodleClient(list.Address, "t").ListSubmissionsAsync(7));
        Assert.Equal((31, "Ana", 50L, true, 3), (one.UserId, one.FullName, one.LastModified, one.ToGrade, one.Comments));

        using var project = new FakeSite("""{"cmid":7,"name":"A","lang":"c","userid":31,"fullname":"Ana","lastmodified":50,"files":[{"name":"main.c","text":"x"}],"comments":[{"id":4,"filename":"main.c","line":1,"comment":"a<b","teacher":"T","time":"now"}]}""");
        var details = await new MoodleClient(project.Address, "t").GetSubmissionAsync(7, 31);
        Assert.Equal(("main.c", "a<b"), (details.Files[0].Name, details.Comments[0].Text));

        using var add = new FakeSite("""{"comments":[]}""");
        await new MoodleClient(add.Address, "t").AddCommentAsync(7, 31, "main.c", 3, "List<int> & č", 50);
        var sent = System.Web.HttpUtility.ParseQueryString(add.Body);
        Assert.Equal("assignsubmission_codelab_ide_add_comment", sent["wsfunction"]);
        Assert.Equal(new[] { "7", "31", "main.c", "3", "List<int> & č", "50" },
            new[] { sent["cmid"], sent["userid"], sent["filename"], sent["line"], sent["comment"], sent["lastmodified"] });
    }

    [Fact]
    public async Task RedirectIsNotFollowed()
    {
        using var site = new FakeSite("", "HTTP/1.1 302 Found\r\nLocation: https://other.example/");
        var error = await Assert.ThrowsAsync<CodeLabException>(() => new MoodleClient(site.Address, "t").GetSiteInfoAsync());
        Assert.Contains("other.example", error.Message);
        Assert.Equal(1, site.Requests);
    }

    [Fact]
    public async Task CodeIsExchanged()
    {
        using var good = new FakeSite("""[{"error":false,"data":{"token":"tok","expires":1}}]""");
        Assert.Equal("tok", await MoodleClient.ExchangeCodeAsync(good.Address, " code ", "v"));
        Assert.Equal("code", (string?)JArray.Parse(good.Body)[0]["args"]!["code"]);
        using var bad = new FakeSite("""[{"error":true,"exception":{"message":"Too old","errorcode":"erroridecode"}}]""");
        var error = await Assert.ThrowsAsync<CodeLabException>(() => MoodleClient.ExchangeCodeAsync(bad.Address, "c", "v"));
        Assert.Equal("Too old", error.Message);
    }

    [Fact]
    public void OnlyRememberedAccountsAreKeptAndEncrypted()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "accounts.dat");
        try
        {
            var store = new AccountStore(path);
            var kept = new Account { Site = "https://a.rs", UserId = 1, Token = "secret-token", Remember = true };
            store.Add(new Account { Site = "https://b.rs", UserId = 2, Token = "t2" });
            Assert.False(File.Exists(path));
            store.Add(kept);
            Assert.Equal(2, store.Accounts.Count);
            Assert.DoesNotContain("secret-token", Encoding.UTF8.GetString(File.ReadAllBytes(path)));
            var again = Assert.Single(new AccountStore(path).Accounts);
            Assert.Equal("secret-token", again.Token);
            store.Remove(kept);
            Assert.False(File.Exists(path));
            File.WriteAllText(path, "broken");
            Assert.Empty(new AccountStore(path).Accounts);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, true);
        }
    }

    /// <summary>A web server that gives one answer to every request.</summary>
    private sealed class FakeSite : IDisposable
    {
        private readonly TcpListener listener = new(IPAddress.Loopback, 0);

        public FakeSite(string answer, string head = "HTTP/1.1 200 OK")
        {
            listener.Start();
            _ = Task.Run(async () =>
            {
                while (true)
                {
                    using var client = await listener.AcceptTcpClientAsync();
                    using var reader = new StreamReader(client.GetStream(), new UTF8Encoding(false));
                    int length = 0;
                    bool expect = false;
                    for (var line = await reader.ReadLineAsync(); !string.IsNullOrEmpty(line); line = await reader.ReadLineAsync())
                    {
                        expect |= line!.StartsWith("Expect:", StringComparison.OrdinalIgnoreCase);
                        if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                        {
                            length = int.Parse(line.Substring(15));
                        }
                    }
                    if (expect)
                    {
                        var go = Encoding.ASCII.GetBytes("HTTP/1.1 100 Continue\r\n\r\n");
                        await client.GetStream().WriteAsync(go, 0, go.Length);
                    }
                    var body = new char[length];
                    var read = await reader.ReadBlockAsync(body, 0, length);
                    Body = new string(body, 0, read);
                    Requests++;
                    var bytes = Encoding.UTF8.GetBytes(answer);
                    var start = Encoding.ASCII.GetBytes($"{head}\r\nContent-Length: {bytes.Length}\r\nConnection: close\r\n\r\n");
                    await client.GetStream().WriteAsync(start, 0, start.Length);
                    await client.GetStream().WriteAsync(bytes, 0, bytes.Length);
                }
            });
        }

        public string Address => $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}";

        public string Body { get; private set; } = "";

        public int Requests { get; private set; }

        public void Dispose() => listener.Stop();
    }
}
