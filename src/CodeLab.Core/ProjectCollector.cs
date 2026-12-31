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
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace CodeLab.Core;

/// <summary>What would be sent to Moodle from a folder.</summary>
public sealed class CollectedProject
{
    /// <summary>The files, the main program first.</summary>
    public List<ProjectFile> Files { get; } = new();

    /// <summary>Files that cannot be sent, with the reason. The student sees them before the project is sent.</summary>
    public List<string> Skipped { get; } = new();

    /// <summary>Why the project cannot be sent at all.</summary>
    public List<string> Errors { get; } = new();

    public int TotalBytes => Files.Sum(f => Encoding.UTF8.GetByteCount(f.Text));

    /// <summary>The same for the same names and texts, in the same order.</summary>
    public string Fingerprint
    {
        get
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            var text = Newtonsoft.Json.JsonConvert.SerializeObject(Files);
            return Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(text)));
        }
    }
}

/// <summary>Reads the project of a student from its folder, by the rules of Moodle.</summary>
public static class ProjectCollector
{
    private static readonly string[] CodeExtensions =
        { ".cs", ".c", ".cpp", ".cc", ".cxx", ".h", ".hpp", ".java", ".py", ".js", ".ts", ".sql", ".resx" };

    public static CollectedProject Collect(string folder, ProjectManifest manifest)
    {
        var project = new CollectedProject();
        foreach (var path in ProjectScaffolder.SourceFiles(folder).OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            var name = path.Substring(folder.TrimEnd('\\', '/').Length + 1).Replace('\\', '/');
            var problem = Problem(path, name, manifest, out var text);
            if (problem == null)
            {
                project.Files.Add(new ProjectFile(name, text));
            }
            else
            {
                // Code that is left out would make a broken submission; a picture or a note may stay behind.
                var code = CodeExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
                (code ? project.Errors : project.Skipped).Add($"{name}: {problem}");
            }
        }
        MoveMainFirst(project, manifest);
        if (project.Files.All(f => f.Text.Trim().Length == 0))
        {
            project.Errors.Add(Strings.Get("ErrorNoFiles"));
        }
        if (manifest.MaxFiles > 0 && project.Files.Count > manifest.MaxFiles)
        {
            project.Errors.Add(Strings.Get("ErrorTooMany", project.Files.Count, manifest.MaxFiles));
        }
        if (project.TotalBytes > ProjectRules.MaxTotalBytes)
        {
            project.Errors.Add(Strings.Get("ErrorTotal", ProjectRules.MaxTotalBytes / 1024));
        }
        return project;
    }

    private static string? Problem(string path, string name, ProjectManifest manifest, out string text)
    {
        text = "";
        if (!ProjectRules.IsValid(name, manifest.Folders, manifest.Desktop))
        {
            return Strings.Get(name.Contains("/") && !manifest.Folders && !manifest.Desktop ? "ErrorFolder" : "ErrorName");
        }
        if (new FileInfo(path).Length > ProjectRules.MaxFileBytes)
        {
            return Strings.Get("ErrorLarge", ProjectRules.MaxFileBytes / 1024);
        }
        var data = File.ReadAllBytes(path);
        try
        {
            text = Decode(data).Replace("\r\n", "\n");
        }
        catch (DecoderFallbackException)
        {
            return Strings.Get("ErrorEncoding");
        }
        return text.IndexOf('\0') >= 0 ? Strings.Get("ErrorBinary") : null;
    }

    private static string Decode(byte[] data)
    {
        // Visual Studio saves some files as UTF-16, with a mark at the start.
        if (data.Length >= 2 && data[0] == 0xFF && data[1] == 0xFE)
        {
            return new UnicodeEncoding(false, true, true).GetString(data, 2, data.Length - 2);
        }
        var start = data.Length >= 3 && data[0] == 0xEF && data[1] == 0xBB && data[2] == 0xBF ? 3 : 0;
        return new UTF8Encoding(false, true).GetString(data, start, data.Length - start);
    }

    /// <summary>The first file is the main program. When the student renamed it, it is the one with Main, outside folders.</summary>
    private static void MoveMainFirst(CollectedProject project, ProjectManifest manifest)
    {
        var at = project.Files.FindIndex(f => string.Equals(f.Name, manifest.MainFile, StringComparison.OrdinalIgnoreCase));
        if (at < 0)
        {
            at = project.Files.FindIndex(f => !f.Name.Contains("/")
                && Regex.IsMatch(f.Text, @"\b(static\s+(async\s+)?[\w<>.]+\s+Main|public\s+static\s+void\s+main|(int|void)\s+main)\s*\("));
        }
        if (at < 0)
        {
            at = project.Files.FindIndex(f => !f.Name.Contains("/"));
        }
        if (at < 0)
        {
            if (project.Files.Count > 0)
            {
                project.Errors.Add(Strings.Get("ErrorMain"));
            }
            return;
        }
        var main = project.Files[at];
        project.Files.RemoveAt(at);
        project.Files.Insert(0, main);
    }
}
