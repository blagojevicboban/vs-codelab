// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace CodeLab.Core;

/// <summary>The rules for the files of a project: the same as in classes/local/project.php of assignsubmission_codelab.</summary>
public static class ProjectRules
{
    public const int MaxFileBytes = 65536;

    public const int MaxTotalBytes = 393216;

    private const int MaxName = 40;

    private const int MaxPath = 100;

    private static readonly Regex Folder = new(@"\A[A-Za-z0-9_]{1,40}\z", RegexOptions.CultureInvariant);

    private static readonly Regex Name = new(@"\A[A-Za-z0-9_]+(\.[A-Za-z0-9_]+)?\z", RegexOptions.CultureInvariant);

    private static readonly Regex DesktopName = new(@"\A[A-Za-z0-9_]+(\.[A-Za-z0-9_]+){0,2}\z", RegexOptions.CultureInvariant);

    private static readonly Regex Reserved = new(@"\A(con|prn|aux|nul|com\d|lpt\d)(\.|\z)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    // Made by Visual Studio or a build. The project files are made here again, and those from Moodle are never written:
    // MSBuild runs what is in them as soon as a project is opened.
    private static readonly string[] SkippedExtensions =
    {
        ".sln", ".slnx", ".slnf", ".csproj", ".vbproj", ".fsproj", ".vcxproj", ".filters", ".proj", ".props", ".targets", ".tasks",
        ".rsp", ".ruleset", ".user", ".suo", ".pubxml", ".exe", ".dll", ".pdb", ".obj", ".o", ".ilk", ".lib", ".class", ".pyc",
        ".pyproj", ".sqlproj", ".vsconfig", ".globalconfig",
    };

    private static readonly string[] SkippedNames =
    {
        "CMakeLists.txt", "CMakePresets.json", "CMakeUserPresets.json", "CMakeSettings.json", "launchSettings.json", "nuget.config",
        "global.json", "packages.config",
    };

    // Visual Studio installs the packages these name when a folder is opened, and a package can run a program then.
    private static readonly string[] InstallingNames = { "package.json", "bower.json", "libman.json" };

    private static readonly string[] SkippedFolders =
        { "bin", "obj", "out", "target", "packages", "node_modules", "__pycache__", "venv", "env", "TestResults", "x64", "ARM64", "Debug", "Release" };

    /// <summary>Whether Moodle takes this name, with / between folders.</summary>
    public static bool IsValid(string name, bool folders, bool desktop)
    {
        var parts = name.Split('/');
        var file = parts[parts.Length - 1];
        return name.Length <= MaxPath && file.Length <= MaxName && (desktop ? DesktopName : Name).IsMatch(file)
            && parts.Length <= (folders || desktop ? 4 : 1)
            && parts.Take(parts.Length - 1).All(p => Folder.IsMatch(p))
            && !parts.Any(p => Reserved.IsMatch(p));
    }

    /// <summary>Whether a file is of the IDE or of a build, not work of the student.</summary>
    public static bool IsSkippedFile(string fileName) =>
        fileName.StartsWith(".", StringComparison.Ordinal)
        || SkippedNames.Contains(fileName, StringComparer.OrdinalIgnoreCase)
        || SkippedExtensions.Contains(Path.GetExtension(fileName), StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether opening a folder with this file can already run something, so a teacher does not get it from a student.</summary>
    public static bool RunsWhenOpened(string fileName) => InstallingNames.Contains(fileName, StringComparer.OrdinalIgnoreCase);

    public static bool IsSkippedFolder(string folderName) =>
        folderName.StartsWith(".", StringComparison.Ordinal) || SkippedFolders.Contains(folderName, StringComparer.OrdinalIgnoreCase);
}
