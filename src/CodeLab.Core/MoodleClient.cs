// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CodeLab.Core;

/// <summary>The web services of one Moodle site for one user.</summary>
public sealed class MoodleClient
{
    private const string Prefix = "assignsubmission_codelab_ide_";

    // A redirect is not followed: it would send the token to another address.
    private static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
    {
        // The tests of an assignment can take a while.
        Timeout = TimeSpan.FromMinutes(3),
    };

    private readonly string token;

    public MoodleClient(string site, string token)
    {
        Site = SiteUrl.Normalize(site);
        this.token = token;
    }

    public string Site { get; }

    /// <summary>The page where the user agrees; port 0 shows the code for copying.</summary>
    public static string AuthorizeUrl(string site, string challenge, string state, int port) =>
        $"{SiteUrl.Normalize(site)}/mod/assign/submission/codelab/ideauth.php?challenge={challenge}&state={state}&port={port}";

    public static async Task<string> ExchangeCodeAsync(string site, string code, string verifier, CancellationToken cancel = default)
    {
        var call = new JArray(new JObject
        {
            ["index"] = 0,
            ["methodname"] = Prefix + "exchange_code",
            ["args"] = new JObject { ["code"] = code.Trim(), ["verifier"] = verifier },
        });
        var content = new StringContent(call.ToString(Formatting.None), Encoding.UTF8, "application/json");
        var answer = await PostAsync(SiteUrl.Normalize(site) + "/lib/ajax/service-nologin.php", content, cancel).ConfigureAwait(false);
        var first = answer is JArray list && list.Count > 0 ? list[0] : answer;
        if (first["error"]?.Type == JTokenType.Boolean && !(bool)first["error"]! && (string?)first["data"]?["token"] is { Length: > 0 } token)
        {
            return token;
        }
        throw Error(first["exception"] as JObject ?? first as JObject);
    }

    public Task<SiteInfo> GetSiteInfoAsync(CancellationToken cancel = default) =>
        CallAsync<SiteInfo>("core_webservice_get_site_info", new(), cancel);

    public async Task<IReadOnlyList<Assignment>> ListAssignmentsAsync(CancellationToken cancel = default)
    {
        var answer = await CallAsync<JObject>(Prefix + "list_assignments", new(), cancel).ConfigureAwait(false);
        return answer["assignments"]?.ToObject<List<Assignment>>() ?? new List<Assignment>();
    }

    public Task<AssignmentDetails> GetAssignmentAsync(int cmId, CancellationToken cancel = default) =>
        CallAsync<AssignmentDetails>(Prefix + "get_assignment", new() { ["cmid"] = cmId.ToString() }, cancel);

    /// <summary>The comments of the teacher; none until the grade is released.</summary>
    public async Task<IReadOnlyList<TeacherComment>> MyCommentsAsync(int cmId, CancellationToken cancel = default)
    {
        var answer = await CallAsync<JObject>(Prefix + "my_comments", new() { ["cmid"] = cmId.ToString() }, cancel).ConfigureAwait(false);
        return answer["comments"]?.ToObject<List<TeacherComment>>() ?? new List<TeacherComment>();
    }

    /// <summary>The saved projects of the students, for a teacher.</summary>
    public async Task<IReadOnlyList<Submission>> ListSubmissionsAsync(int cmId, CancellationToken cancel = default)
    {
        var answer = await CallAsync<JObject>(Prefix + "list_submissions", new() { ["cmid"] = cmId.ToString() }, cancel).ConfigureAwait(false);
        return answer["submissions"]?.ToObject<List<Submission>>() ?? new List<Submission>();
    }

    public Task<SubmissionDetails> GetSubmissionAsync(int cmId, int studentId, CancellationToken cancel = default) =>
        CallAsync<SubmissionDetails>(Prefix + "get_submission",
            new() { ["cmid"] = cmId.ToString(), ["userid"] = studentId.ToString() }, cancel);

    /// <param name="line">The line in the file Moodle has, from 1.</param>
    /// <param name="lastModified">The project the line is from; Moodle refuses a line of an older one.</param>
    public Task AddCommentAsync(int cmId, int studentId, string fileName, int line, string text, long lastModified,
        CancellationToken cancel = default) =>
        CallAsync<JObject>(Prefix + "add_comment", new()
        {
            ["cmid"] = cmId.ToString(),
            ["userid"] = studentId.ToString(),
            ["filename"] = fileName,
            ["line"] = line.ToString(),
            ["comment"] = text,
            ["lastmodified"] = lastModified.ToString(),
        }, cancel);

    public Task DeleteCommentAsync(int cmId, int studentId, int commentId, CancellationToken cancel = default) =>
        CallAsync<JObject>(Prefix + "delete_comment", new()
        {
            ["cmid"] = cmId.ToString(), ["userid"] = studentId.ToString(), ["commentid"] = commentId.ToString(),
        }, cancel);

    public Task<TestResult> RunTestsAsync(int cmId, IEnumerable<ProjectFile> files, CancellationToken cancel = default) =>
        CallAsync<TestResult>(Prefix + "run_tests",
            new() { ["cmid"] = cmId.ToString(), ["files"] = JsonConvert.SerializeObject(files) }, cancel);

    /// <param name="lastModified">The submission the files were made from; Moodle does not replace a newer one.</param>
    /// <param name="final">Submit the draft for grading.</param>
    /// <param name="acceptStatement">The student accepts the submission statement.</param>
    public Task<SubmitResult> SubmitAsync(int cmId, IEnumerable<ProjectFile> files, long lastModified, bool final,
        bool acceptStatement, CancellationToken cancel = default) =>
        CallAsync<SubmitResult>(Prefix + "submit", new()
        {
            ["cmid"] = cmId.ToString(),
            ["files"] = JsonConvert.SerializeObject(files),
            ["lastmodified"] = lastModified.ToString(),
            ["final"] = final ? "1" : "0",
            ["acceptstatement"] = acceptStatement ? "1" : "0",
        }, cancel);

    private async Task<T> CallAsync<T>(string function, Dictionary<string, string> args, CancellationToken cancel)
    {
        args["wstoken"] = token;
        args["wsfunction"] = function;
        args["moodlewsrestformat"] = "json";
        // Not FormUrlEncodedContent: in .NET Framework it refuses values over 64 KB.
        var body = new StringBuilder();
        foreach (var pair in args)
        {
            body.Append(body.Length > 0 ? "&" : "").Append(pair.Key).Append('=').Append(WebUtility.UrlEncode(pair.Value));
        }
        var content = new StringContent(body.ToString(), Encoding.UTF8, "application/x-www-form-urlencoded");
        var answer = await PostAsync(Site + "/webservice/rest/server.php", content, cancel).ConfigureAwait(false);
        if (answer is JObject problem && problem["exception"] != null)
        {
            throw Error(problem);
        }
        return answer.ToObject<T>() ?? throw new CodeLabException(Strings.Get("ErrorAnswer"));
    }

    private static async Task<JToken> PostAsync(string url, HttpContent content, CancellationToken cancel)
    {
        try
        {
            using var response = await Http.PostAsync(url, content, cancel).ConfigureAwait(false);
            if ((int)response.StatusCode is >= 300 and < 400)
            {
                throw new CodeLabException(Strings.Get("ErrorRedirect", response.Headers.Location?.ToString() ?? ""));
            }
            if (!response.IsSuccessStatusCode)
            {
                throw new CodeLabException(Strings.Get("ErrorHttp", (int)response.StatusCode));
            }
            return JToken.Parse(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
        }
        catch (JsonException e)
        {
            throw new CodeLabException(Strings.Get("ErrorAnswer"), "", e);
        }
        catch (HttpRequestException e)
        {
            throw new CodeLabException(Strings.Get("ErrorNetwork", (e.InnerException ?? e).Message), "", e);
        }
        catch (OperationCanceledException e) when (!cancel.IsCancellationRequested)
        {
            throw new CodeLabException(Strings.Get("ErrorTimeout"), "", e);
        }
    }

    private static CodeLabException Error(JObject? problem)
    {
        var code = (string?)problem?["errorcode"] ?? "";
        var message = (string?)problem?["message"];
        return new CodeLabException(code is "invalidtoken" or "invalidtimedtoken" ? Strings.Get("ErrorSignIn")
            : string.IsNullOrWhiteSpace(message) ? Strings.Get("ErrorAnswer") : message!, code);
    }
}
