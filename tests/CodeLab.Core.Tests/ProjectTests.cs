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
using System.Text;
using CodeLab.Core;
using Xunit;

namespace CodeLab.Core.Tests;

public sealed class ProjectTests : IDisposable
{
    private static readonly Account Ana = new() { Site = "https://moodle.tsp.edu.rs", UserId = 5, FullName = "Ана Ђурић" };

    private readonly string root = Path.Combine(Path.GetTempPath(), "codelab-" + Guid.NewGuid().ToString("N"));

    public ProjectTests() => Directory.CreateDirectory(root);

    public void Dispose() => Directory.Delete(root, true);

    private static AssignmentDetails WinForms(params ProjectFile[] files) => new()
    {
        CmId = 7, Name = "Вежба 1: Šifre", Course = "Programiranje", Lang = "csharp", Desktop = true, Folders = true, MaxFiles = 15,
        LastModified = 42, Files = files.ToList(),
    };

    private void Put(string name, string text) => Put(name, new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(text)).ToArray());

    private void Put(string name, byte[] data)
    {
        var path = Path.Combine(root, name.Replace('/', '\\'));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, data);
    }

    [Theory]
    [InlineData("Form1.Designer.cs", true, true, true)]
    [InlineData("Form1.Designer.cs", true, false, false)]
    [InlineData("Properties/Resources.Designer.cs", false, true, true)]
    [InlineData("Models/Shape.cs", false, false, false)]
    [InlineData("Models/Shape.cs", true, false, true)]
    [InlineData("a/b/c/d/e.cs", true, true, false)]
    [InlineData("../evil.cs", true, true, false)]
    [InlineData("/evil.cs", true, true, false)]
    [InlineData("C:/evil.cs", true, true, false)]
    [InlineData("a\\b.cs", true, true, false)]
    [InlineData("nul.cs", true, true, false)]
    [InlineData("Šifra.cs", true, true, false)]
    [InlineData("a.cs\n", true, true, false)]
    public void NamesFollowTheRulesOfMoodle(string name, bool folders, bool desktop, bool expected) =>
        Assert.Equal(expected, ProjectRules.IsValid(name, folders, desktop));

    [Fact]
    public void FolderKeepsUsersAndAssignmentsApart()
    {
        var folder = ProjectScaffolder.FolderFor(@"C:\CodeLab", Ana, WinForms());
        Assert.Equal(@"C:\CodeLab\moodle_tsp_edu_rs\Ana_Djuric_5\Programiranje\Vezba_1_Sifre_7", folder);
        Assert.Equal("x", ProjectScaffolder.SafeName("../..", 40));
    }

    [Fact]
    public void ProjectIsFoundAfterTheAssignmentIsRenamed()
    {
        var folder = ProjectScaffolder.FolderFor(root, Ana, WinForms());
        Assert.Null(ProjectScaffolder.Find(root, Ana, WinForms()));
        ProjectScaffolder.Write(folder, Ana, WinForms(), "net9.0");
        ProjectScaffolder.BackUp(folder, DateTime.Now);
        Assert.Equal(folder, ProjectScaffolder.Find(root, Ana, new Assignment { CmId = 7, Name = "New", Course = "Other" }));
        Assert.Null(ProjectScaffolder.Find(root, Ana, new Assignment { CmId = 8 }));
        Assert.Null(ProjectScaffolder.Find(root, new Account { Site = Ana.Site, UserId = 6 }, WinForms()));
    }

    [Fact]
    public void ProjectGoesThereAndBack()
    {
        var files = new[]
        {
            new ProjectFile("Program.cs", "namespace Igra.App;\nclass P { }\n"),
            new ProjectFile("Form1.Designer.cs", "// č\n"),
            new ProjectFile("Properties/Resources.resx", "<root />"),
        };
        var opened = ProjectScaffolder.Write(root, Ana, WinForms(files), "net9.0");
        Assert.Equal(Path.Combine(root, "Vezba_1_Sifre.sln"), opened);
        Assert.Equal(opened, ProjectScaffolder.Existing(root));
        var project = File.ReadAllText(Path.Combine(root, "Vezba_1_Sifre.csproj"));
        Assert.Contains("<TargetFramework>net9.0-windows</TargetFramework>", project);
        Assert.Contains("<RootNamespace>Igra.App</RootNamespace>", project);
        Assert.Contains("    <NoWarn>$(NoWarn);IDE1006</NoWarn>", project);

        Put("bin/Debug/x.txt", "x");
        Put(".vs/x.txt", "x");
        var manifest = ProjectManifest.Read(root)!;
        Assert.True(manifest.IsOf(Ana, 7));
        Assert.False(manifest.IsOf(new Account { Site = Ana.Site, UserId = 6 }, 7));
        Assert.Equal(42, manifest.LastModified);
        var back = ProjectCollector.Collect(root, manifest);
        Assert.Empty(back.Errors);
        Assert.Empty(back.Skipped);
        Assert.Equal(new[] { "Program.cs", "Form1.Designer.cs", "Properties/Resources.resx" }, back.Files.Select(f => f.Name));
        Assert.Equal(files[1].Text, back.Files[1].Text);
    }

    [Fact]
    public void ProjectFilesFromMoodleAreNotWritten()
    {
        var names = new[] { "Program.cs", "Evil.csproj", "evil.targets", "nuget.config", "../out.cs", "Directory.Build.props", "msbuild.rsp" };
        ProjectScaffolder.Write(root, Ana, WinForms(names.Select(n => new ProjectFile(n, "evil")).ToArray()), "net9.0");
        Assert.Equal(new[] { ".codelab.json", "Program.cs", "Vezba_1_Sifre.csproj", "Vezba_1_Sifre.sln" },
            Directory.GetFiles(root, "*", SearchOption.AllDirectories).Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal));
        Assert.False(File.Exists(Path.Combine(root, "..", "out.cs")));
    }

    [Fact]
    public void ProblemsAreReported()
    {
        var manifest = new ProjectManifest { MaxFiles = 2, MainFile = "Program.cs", Lang = "csharp" };
        Put("Main2.cs", "class A { static void Main() { } }");
        Put("Zeta.cs", "class Z { }");
        Put("Alfa.cs", "class B { }");
        Put("Šifra.cs", "class C { }");
        Put("Models/D.cs", "class D { }");
        Put("slika.png", new byte[] { 1, 0, 2 });
        Put("Big.cs", new string('x', 70000));
        Put("Ansi.cs", new byte[] { (byte)'/', (byte)'/', 0xE8 });
        var project = ProjectCollector.Collect(root, manifest);
        Assert.Equal("Main2.cs", project.Files[0].Name);
        Assert.Single(project.Skipped);
        foreach (var name in new[] { "Šifra.cs", "Models/D.cs", "Big.cs", "Ansi.cs" })
        {
            Assert.Contains(project.Errors, e => e.StartsWith(name + ":"));
        }
        Assert.Equal(5, project.Errors.Count);
    }

    [Fact]
    public void EmptyFolderHasNothingToSend() =>
        Assert.Single(ProjectCollector.Collect(root, new ProjectManifest { MaxFiles = 5 }).Errors);

    [Fact]
    public void Utf16IsRead()
    {
        Put("Program.cs", Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes("// č")).ToArray());
        Assert.Equal("// č", ProjectCollector.Collect(root, new ProjectManifest { MaxFiles = 5 }).Files[0].Text);
    }

    [Fact]
    public void BackupKeepsTheOldFiles()
    {
        var folder = Path.Combine(root, "p");
        ProjectScaffolder.Write(folder, Ana, WinForms(new ProjectFile("Program.cs", "old"), new ProjectFile("Extra.cs", "old")), "net9.0");
        var copy = ProjectScaffolder.BackUp(folder, new DateTime(2026, 12, 30));
        ProjectScaffolder.Write(folder, Ana, WinForms(new ProjectFile("Program.cs", "new")), "net9.0");
        Assert.Equal("old", File.ReadAllText(Path.Combine(copy, "Extra.cs")));
        Assert.False(File.Exists(Path.Combine(folder, "Extra.cs")));
        Assert.Equal("new", File.ReadAllText(Path.Combine(folder, "Program.cs")));
    }

    [Fact]
    public void ProjectOfAStudentIsApartFromTheOwnOne()
    {
        var submission = new SubmissionDetails
        {
            CmId = 7, Name = "Вежба 1", Lang = "csharp", Desktop = true, UserId = 31, FullName = "Петар Илић", LastModified = 50,
            Files =
            {
                new ProjectFile("Program.cs", "x"), new ProjectFile("package.json", "{}"), new ProjectFile("Evil.csproj", "<Project />"),
                new ProjectFile("../out.cs", "x"),
            },
        };
        var assignment = WinForms(new ProjectFile("Program.cs", "mine"));
        var folder = ProjectScaffolder.FolderForSubmission(root, Ana, submission);
        Assert.Null(ProjectScaffolder.FindSubmission(root, Ana, 7, 31));
        var solution = ProjectScaffolder.WriteSubmission(folder, Ana, submission, "net9.0");
        Assert.Equal("Petar_Ilic.sln", Path.GetFileName(solution));
        Assert.Equal(new[] { ".codelab.json", "Petar_Ilic.csproj", "Petar_Ilic.sln", "Program.cs" },
            Directory.GetFiles(root, "*", SearchOption.AllDirectories).Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal));
        Assert.Equal(folder, ProjectScaffolder.FindSubmission(root, Ana, 7, 31));
        Assert.Null(ProjectScaffolder.FindSubmission(root, Ana, 7, 3));
        Assert.Null(ProjectScaffolder.FindSubmission(root, new Account { Site = Ana.Site, UserId = 6 }, 7, 31));
        Assert.Null(ProjectScaffolder.Find(root, Ana, assignment));

        // A new name in Moodle does not make a second project in the folder.
        submission.FullName = "Петар Петровић";
        Assert.Equal(solution, ProjectScaffolder.WriteSubmission(folder, Ana, submission, "net9.0"));
        Assert.Single(Directory.GetFiles(folder, "*.csproj"));

        submission.Files.RemoveAt(0);
        submission.Files.RemoveRange(1, 2);
        Assert.Throws<CodeLabException>(() => ProjectScaffolder.WriteSubmission(folder, Ana, submission, "net9.0"));
    }

    [Theory]
    [InlineData("8.0.400 9.0.100 11.0.101", 18, "net11.0")]
    [InlineData("8.0.400 9.0.100 11.0.101", 17, "net9.0")]
    [InlineData("11.0.101", 17, "net8.0")]
    [InlineData("6.0.100 NuGetFallbackFolder", 18, "net8.0")]
    [InlineData("", 18, "net8.0")]
    public void FrameworkIsTheNewestThatWorks(string sdks, int studio, string expected) =>
        Assert.Equal(expected, DotNetSdk.Framework(sdks.Split(' '), studio));

    [Fact]
    public void DescriptionBecomesText() => Assert.Equal("Napravi formu & dugme.\n\n- jedan\n- dva",
        PlainText.FromHtml("<p>Napravi\n <b>formu</b> &amp; dugme.</p><script>alert(1)</script><ul><li>jedan</li><li>dva</li></ul>"));
}
