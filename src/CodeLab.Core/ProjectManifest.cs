// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.IO;
using Newtonsoft.Json;

namespace CodeLab.Core;

/// <summary>The file .codelab.json in the folder of a project: which assignment and which user it belongs to.</summary>
public sealed class ProjectManifest
{
    public const string FileName = ".codelab.json";

    [JsonProperty("site")] public string Site { get; set; } = "";
    [JsonProperty("userid")] public int UserId { get; set; }
    [JsonProperty("cmid")] public int CmId { get; set; }
    [JsonProperty("lang")] public string Lang { get; set; } = "";
    [JsonProperty("desktop")] public bool Desktop { get; set; }
    [JsonProperty("folders")] public bool Folders { get; set; }
    [JsonProperty("maxfiles")] public int MaxFiles { get; set; }
    [JsonProperty("mainfile")] public string MainFile { get; set; } = "";

    /// <summary>The time of the submission the files here were made from, 0 when there was none.</summary>
    [JsonProperty("lastmodified")] public long LastModified { get; set; }

    /// <summary>The fingerprint of the files the Moodle tests ran on last, see CollectedProject.</summary>
    [JsonProperty("tested")] public string Tested { get; set; } = "";

    /// <summary>The student whose project a teacher opened here, 0 when the project is of the user.</summary>
    [JsonProperty("studentid")] public int StudentId { get; set; }

    /// <summary>Whether this user made the folder.</summary>
    public bool IsBy(Account account) =>
        UserId == account.UserId && string.Equals(Site, account.Site, StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether this is the project of this user, or of a student of this user, for an assignment.</summary>
    public bool IsOf(Account account, int cmId, int studentId = 0) => IsBy(account) && CmId == cmId && StudentId == studentId;

    public static ProjectManifest? Read(string folder)
    {
        try
        {
            var path = Path.Combine(folder, FileName);
            return File.Exists(path) ? JsonConvert.DeserializeObject<ProjectManifest>(File.ReadAllText(path)) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    public void Write(string folder) =>
        File.WriteAllText(Path.Combine(folder, FileName), JsonConvert.SerializeObject(this, Formatting.Indented));
}
