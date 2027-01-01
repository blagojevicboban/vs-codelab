// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;

namespace CodeLab.Core;

/// <summary>Writes the files of an assignment into a folder, with a project that Visual Studio opens and runs.</summary>
public static class ProjectScaffolder
{
    private const string CSharpKind = "{9A19103F-16F7-4668-BE54-9A1E7A4F7556}";

    private const string CppKind = "{8BC9CEB8-8B4A-11D0-8D11-00A0C91BC942}";

    /// <summary>The folder of the projects of students, beside those of the courses.</summary>
    private const string GradingFolder = "grading";

    private static readonly UTF8Encoding Utf8 = new(false);

    public static string DefaultRoot =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "CodeLab");

    /// <summary>
    /// The folder of an assignment. The user is a part of it, since students can share a Windows account; the number of the
    /// assignment keeps two assignments of the same name apart.
    /// </summary>
    public static string FolderFor(string root, Account account, Assignment assignment) => Path.Combine(root,
        SafeName(new Uri(account.Site).Host, 40), SafeName(account.FullName, 40) + "_" + account.UserId,
        SafeName(assignment.Course, 40), SafeName(assignment.Name, 40) + "_" + assignment.CmId);

    /// <summary>A name for a folder: ASCII letters, digits, - and _, since not every compiler takes others in a path.</summary>
    public static string SafeName(string text, int length)
    {
        var plain = new StringBuilder();
        foreach (var c in Latin(text).Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                plain.Append(c < 128 && (char.IsLetterOrDigit(c) || c is '-' or '_') ? c : '_');
            }
        }
        var name = Regex.Replace(plain.ToString(), "_+", "_").Trim('_');
        name = name.Length > length ? name.Substring(0, length).Trim('_') : name;
        return name.Length == 0 ? "x" : name;
    }

    /// <summary>
    /// The folder where this user has the project of an assignment, or null. It is found by the numbers, so a new name of the
    /// assignment, the course or the user does not lose it.
    /// </summary>
    public static string? Find(string root, Account account, Assignment assignment)
    {
        var site = Path.Combine(root, SafeName(new Uri(account.Site).Host, 40));
        if (!Directory.Exists(site))
        {
            return null;
        }
        return Directory.GetDirectories(site, "*_" + account.UserId).SelectMany(Directory.GetDirectories)
            .SelectMany(course => Directory.GetDirectories(course, "*_" + assignment.CmId))
            .FirstOrDefault(folder => ProjectManifest.Read(folder)?.IsOf(account, assignment.CmId) == true);
    }

    /// <summary>The folder for the project of a student that a teacher opens. The names are short, since a build adds to the path.</summary>
    public static string FolderForSubmission(string root, Account teacher, SubmissionDetails submission) => Path.Combine(root,
        SafeName(new Uri(teacher.Site).Host, 40), SafeName(teacher.FullName, 40) + "_" + teacher.UserId, GradingFolder,
        SafeName(submission.Name, 24) + "_" + submission.CmId, SafeName(submission.FullName, 24) + "_" + submission.UserId);

    /// <summary>The folder where a teacher has the project of a student, or null.</summary>
    public static string? FindSubmission(string root, Account teacher, int cmId, int studentId)
    {
        var site = Path.Combine(root, SafeName(new Uri(teacher.Site).Host, 40));
        if (!Directory.Exists(site))
        {
            return null;
        }
        return Directory.GetDirectories(site, "*_" + teacher.UserId).Select(user => Path.Combine(user, GradingFolder))
            .Where(Directory.Exists).SelectMany(grading => Directory.GetDirectories(grading, "*_" + cmId))
            .SelectMany(assignment => Directory.GetDirectories(assignment, "*_" + studentId))
            .FirstOrDefault(folder => ProjectManifest.Read(folder)?.IsOf(teacher, cmId, studentId) == true);
    }

    /// <summary>
    /// Write the project of a student for a teacher. It gets the name of the student, which Visual Studio shows in its title.
    /// </summary>
    /// <returns>What Visual Studio opens.</returns>
    public static string WriteSubmission(string folder, Account teacher, SubmissionDetails submission, string framework)
    {
        var files = submission.Files.Where(f => !ProjectRules.RunsWhenOpened(Path.GetFileName(f.Name))).ToList();
        if (files.Count == 0)
        {
            throw new CodeLabException(Strings.Get("NoStudentFiles"));
        }
        var details = new AssignmentDetails
        {
            CmId = submission.CmId,
            Name = submission.FullName,
            Lang = submission.Lang,
            Desktop = submission.Desktop,
            Folders = submission.Folders,
            MaxFiles = submission.MaxFiles,
            LastModified = submission.LastModified,
            Files = files,
        };
        return Write(folder, teacher, details, framework, submission.UserId);
    }

    /// <summary>Move the files that are there now into a new folder beside, so that nothing of the student is lost.</summary>
    /// <returns>The folder with the old files.</returns>
    public static string BackUp(string folder, DateTime now)
    {
        var target = folder + "_backup_" + now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        CopyFolder(folder, target);
        foreach (var file in SourceFiles(folder).ToList())
        {
            File.Delete(file);
        }
        return target;
    }

    /// <summary>Write the project.</summary>
    /// <param name="folder">The folder, made when it is not there.</param>
    /// <param name="account">Whose project it is.</param>
    /// <param name="assignment">The assignment with its files.</param>
    /// <param name="framework">The framework of a C# project, see DotNetSdk.</param>
    /// <param name="studentId">The student whose project a teacher opens, 0 for the project of the user.</param>
    /// <returns>What Visual Studio opens: a solution, or the folder when there is no kind of project for the language.</returns>
    public static string Write(string folder, Account account, AssignmentDetails assignment, string framework,
        int studentId = 0)
    {
        var files = (assignment.Files.Count > 0 ? assignment.Files : assignment.Starter)
            .Where(f => ProjectRules.IsValid(f.Name, true, true) && !ProjectRules.IsSkippedFile(Path.GetFileName(f.Name))).ToList();
        if (files.Count == 0)
        {
            files.Add(new ProjectFile(MainFileName(assignment.Lang), assignment.Desktop ? "" : EmptyMain(assignment.Lang)));
        }
        Directory.CreateDirectory(folder);
        foreach (var file in files)
        {
            var path = Path.Combine(folder, file.Name.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, file.Text.Replace("\r\n", "\n").Replace("\n", "\r\n"), Utf8);
        }
        new ProjectManifest
        {
            Site = account.Site,
            UserId = account.UserId,
            CmId = assignment.CmId,
            Lang = assignment.Lang,
            Desktop = assignment.Desktop,
            Folders = assignment.Folders,
            MaxFiles = assignment.MaxFiles,
            MainFile = files[0].Name,
            LastModified = assignment.LastModified,
            StudentId = studentId,
        }.Write(folder);

        // After a new name in Moodle the project here keeps the old one: two projects in one folder do not build.
        var solution = Directory.GetFiles(folder, "*.sln").FirstOrDefault();
        var name = solution == null ? SafeName(assignment.Name, 40) : Path.GetFileNameWithoutExtension(solution);
        switch (assignment.Lang)
        {
            case "csharp":
                File.WriteAllText(Path.Combine(folder, name + ".csproj"),
                    CSharpProject(framework, assignment.Desktop, RootNamespace(files, name)), Utf8);
                return Solution(folder, name, name + ".csproj", CSharpKind, "Any CPU");
            case "c":
            case "cpp":
                File.WriteAllText(Path.Combine(folder, name + ".vcxproj"), CppProject(files, name), Utf8);
                return Solution(folder, name, name + ".vcxproj", CppKind, "x64");
            default:
                return folder;
        }
    }

    /// <summary>What to open in a folder that was made before.</summary>
    public static string Existing(string folder) =>
        Directory.Exists(folder) ? Directory.GetFiles(folder, "*.sln").FirstOrDefault() ?? folder : folder;

    /// <summary>
    /// The path of a file that Moodle names, or null when it is not here. The name comes from the site, so it must not lead
    /// out of the folder.
    /// </summary>
    public static string? PathOf(string folder, string name)
    {
        var path = ProjectRules.IsValid(name, true, true) ? Path.Combine(folder, name.Replace('/', Path.DirectorySeparatorChar)) : null;
        return File.Exists(path) ? path : null;
    }

    /// <summary>The files of a folder without those of the IDE and of a build.</summary>
    internal static IEnumerable<string> SourceFiles(string folder)
    {
        foreach (var file in Directory.GetFiles(folder).Where(f => !ProjectRules.IsSkippedFile(Path.GetFileName(f))))
        {
            yield return file;
        }
        foreach (var inner in Directory.GetDirectories(folder))
        {
            // A link could lead anywhere on the computer.
            var link = (File.GetAttributes(inner) & FileAttributes.ReparsePoint) != 0;
            if (!link && !ProjectRules.IsSkippedFolder(Path.GetFileName(inner)))
            {
                foreach (var file in SourceFiles(inner))
                {
                    yield return file;
                }
            }
        }
    }

    private static void CopyFolder(string folder, string target)
    {
        foreach (var file in SourceFiles(folder).ToList())
        {
            var path = Path.Combine(target, file.Substring(folder.Length).TrimStart(Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.Copy(file, path);
        }
    }

    private static string MainFileName(string lang) => lang switch
    {
        "csharp" => "Program.cs",
        "c" => "main.c",
        "cpp" => "main.cpp",
        "python" => "main.py",
        "java" => "Main.java",
        "javascript" => "main.js",
        "typescript" => "main.ts",
        "mysql" => "main.sql",
        _ => "main.txt",
    };

    private static string EmptyMain(string lang) => lang switch
    {
        "csharp" => "using System;\n\nclass Program\n{\n    static void Main()\n    {\n    }\n}\n",
        "c" => "#include <stdio.h>\n\nint main(void)\n{\n    return 0;\n}\n",
        "cpp" => "#include <iostream>\n\nint main()\n{\n    return 0;\n}\n",
        _ => "",
    };

    /// <summary>
    /// The namespace of the main program: the WinForms class ApplicationConfiguration is made in the root namespace, so it has
    /// to be the one the student used.
    /// </summary>
    private static string RootNamespace(IReadOnlyList<ProjectFile> files, string name)
    {
        foreach (var file in files.Where(f => f.Name.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)))
        {
            var found = Regex.Match(file.Text, @"^\s*namespace\s+([A-Za-z_][\w.]*)", RegexOptions.Multiline);
            if (found.Success)
            {
                return found.Groups[1].Value;
            }
        }
        var safe = name.Replace('-', '_');
        return char.IsDigit(safe[0]) ? "_" + safe : safe;
    }

    // IDE1006 is about the names the designer gives, like btnAdd_Click: beside the comments of the teacher it only confuses.
    private static string CSharpProject(string framework, bool desktop, string space) => $"""
        <Project Sdk="Microsoft.NET.Sdk">

          <PropertyGroup>
            <OutputType>{(desktop ? "WinExe" : "Exe")}</OutputType>
            <TargetFramework>{framework}{(desktop ? "-windows" : "")}</TargetFramework>
            <RootNamespace>{SecurityElement.Escape(space)}</RootNamespace>
            {(desktop
                ? "<UseWindowsForms>true</UseWindowsForms>\r\n    <Nullable>enable</Nullable>\r\n    <ImplicitUsings>enable</ImplicitUsings>"
                : "<ImplicitUsings>disable</ImplicitUsings>")}
            <NoWarn>$(NoWarn);IDE1006</NoWarn>
          </PropertyGroup>

        </Project>

        """;

    private static string CppProject(IEnumerable<ProjectFile> files, string name)
    {
        var items = new StringBuilder();
        foreach (var file in files)
        {
            var extension = Path.GetExtension(file.Name).ToLowerInvariant();
            var kind = extension is ".c" or ".cpp" or ".cc" or ".cxx" ? "ClCompile" : extension is ".h" or ".hpp" ? "ClInclude" : "None";
            items.Append($"    <{kind} Include=\"{SecurityElement.Escape(file.Name.Replace('/', '\\'))}\" />\r\n");
        }
        return $"""
            <?xml version="1.0" encoding="utf-8"?>
            <Project DefaultTargets="Build" xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
              <ItemGroup Label="ProjectConfigurations">
                <ProjectConfiguration Include="Debug|x64"><Configuration>Debug</Configuration><Platform>x64</Platform></ProjectConfiguration>
                <ProjectConfiguration Include="Release|x64"><Configuration>Release</Configuration><Platform>x64</Platform></ProjectConfiguration>
              </ItemGroup>
              <PropertyGroup Label="Globals">
                <ProjectGuid>{ProjectGuid(name)}</ProjectGuid>
                <WindowsTargetPlatformVersion>10.0</WindowsTargetPlatformVersion>
              </PropertyGroup>
              <Import Project="$(VCTargetsPath)\Microsoft.Cpp.Default.props" />
              <PropertyGroup Label="Configuration">
                <ConfigurationType>Application</ConfigurationType>
                <UseDebugLibraries Condition="'$(Configuration)' == 'Debug'">true</UseDebugLibraries>
                <PlatformToolset>$(DefaultPlatformToolset)</PlatformToolset>
                <CharacterSet>Unicode</CharacterSet>
              </PropertyGroup>
              <Import Project="$(VCTargetsPath)\Microsoft.Cpp.props" />
              <ItemDefinitionGroup>
                <ClCompile>
                  <WarningLevel>Level3</WarningLevel>
                  <PreprocessorDefinitions>_CRT_SECURE_NO_WARNINGS;%(PreprocessorDefinitions)</PreprocessorDefinitions>
                  <LanguageStandard>stdcpp17</LanguageStandard>
                  <AdditionalOptions>/utf-8 %(AdditionalOptions)</AdditionalOptions>
                </ClCompile>
                <Link><SubSystem>Console</SubSystem></Link>
              </ItemDefinitionGroup>
              <ItemGroup>
            {items.ToString().TrimEnd()}
              </ItemGroup>
              <Import Project="$(VCTargetsPath)\Microsoft.Cpp.targets" />
            </Project>

            """;
    }

    private static string Solution(string folder, string name, string project, string kind, string platform)
    {
        var guid = ProjectGuid(name);
        var text = new StringBuilder("\r\nMicrosoft Visual Studio Solution File, Format Version 12.00\r\n# Visual Studio Version 17\r\n");
        text.Append($"Project(\"{kind}\") = \"{name}\", \"{project}\", \"{guid}\"\r\nEndProject\r\nGlobal\r\n");
        text.Append("\tGlobalSection(SolutionConfigurationPlatforms) = preSolution\r\n");
        foreach (var configuration in new[] { "Debug", "Release" })
        {
            text.Append($"\t\t{configuration}|{platform} = {configuration}|{platform}\r\n");
        }
        text.Append("\tEndGlobalSection\r\n\tGlobalSection(ProjectConfigurationPlatforms) = postSolution\r\n");
        foreach (var configuration in new[] { "Debug", "Release" })
        {
            text.Append($"\t\t{guid}.{configuration}|{platform}.ActiveCfg = {configuration}|{platform}\r\n");
            text.Append($"\t\t{guid}.{configuration}|{platform}.Build.0 = {configuration}|{platform}\r\n");
        }
        text.Append("\tEndGlobalSection\r\nEndGlobal\r\n");
        var path = Path.Combine(folder, name + ".sln");
        File.WriteAllText(path, text.ToString(), Utf8);
        return path;
    }

    /// <summary>The same project has the same number after every download.</summary>
    private static string ProjectGuid(string name)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        return new Guid(sha.ComputeHash(Encoding.UTF8.GetBytes(name)).Take(16).ToArray()).ToString("B").ToUpperInvariant();
    }

    /// <summary>Serbian Cyrillic and the letters that have no accent to remove.</summary>
    private static string Latin(string text)
    {
        const string from = "абвгдђежзијклљмнњопрстћуфхцчџшđ";
        string[] to =
        {
            "a", "b", "v", "g", "d", "dj", "e", "z", "z", "i", "j", "k", "l", "lj", "m", "n", "nj", "o", "p", "r", "s", "t", "c", "u", "f",
            "h", "c", "c", "dz", "s", "dj",
        };
        var result = new StringBuilder();
        foreach (var c in text)
        {
            var at = from.IndexOf(char.ToLowerInvariant(c));
            var latin = at < 0 ? c.ToString() : to[at];
            result.Append(at >= 0 && char.IsUpper(c) ? char.ToUpperInvariant(latin[0]) + latin.Substring(1) : latin);
        }
        return result.ToString();
    }
}
