// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Resources;
using System.Text.RegularExpressions;
using CodeLab.Core;
using Xunit;

namespace CodeLab.Core.Tests;

public sealed class CommentAndLanguageTests
{
    private const string Submitted = "using System;\n\nclass A\n{\n    int x;\n    int y;\n}\n";

    [Theory]
    // Not changed, and changed only in the spaces and the ends of the lines.
    [InlineData(5, "using System;\n\nclass A\n{\n    int x;\n    int y;\n}\n", 5)]
    [InlineData(5, "using System;\r\n\r\nclass A\r\n{\r\n\tint x;\r\n\tint y;\r\n}\r\n", 5)]
    // Lines added before, after and on both sides.
    [InlineData(5, "using System;\nusing System.IO;\n\nclass A\n{\n    int x;\n    int y;\n}\n", 6)]
    [InlineData(5, "using System;\n\nclass A\n{\n    int x;\n    int y;\n    int z;\n}\n", 5)]
    [InlineData(5, "// me\nusing System;\n\nclass A\n{\n    int x;\n    int y;\n    int z;\n}\n", 6)]
    // The line itself changed, or everything went away.
    [InlineData(5, "using System;\n\nclass A\n{\n    long x;\n    int y;\n}\n", 5)]
    [InlineData(5, "using System;\n\nclass A\n{\n}\n", 5)]
    [InlineData(5, "", 1)]
    // A number that is not in the submitted file.
    [InlineData(99, "a\nb", 2)]
    [InlineData(0, "a\nb", 1)]
    public void LineOfACommentIsFoundInChangedCode(int line, string current, int expected) =>
        Assert.Equal(expected, LineMap.Find(Submitted, line, current));

    [Theory]
    [InlineData("", "en-US", "sr-Latn-RS", "sr-Latn")]
    [InlineData("", "en-US", "sr-Cyrl-RS", "sr-Cyrl")]
    [InlineData("", "en-US", "en-GB", "en-US")]
    [InlineData("", "de-DE", "sr-Latn-RS", "de-DE")]
    [InlineData("en", "en-US", "sr-Latn-RS", "en")]
    [InlineData("sr-Cyrl", "en-US", "en-US", "sr-Cyrl")]
    public void LanguageIsChosen(string chosen, string studio, string region, string expected) =>
        Assert.Equal(expected, Language.Resolve(chosen, new CultureInfo(studio), new CultureInfo(region)).Name);

    [Fact]
    public void ChoiceIsKept()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "language.txt");
        Assert.Equal("", Language.Load(path));
        try
        {
            Language.Save(path, "sr-Cyrl");
            Assert.Equal("sr-Cyrl", Language.Load(path));
            File.WriteAllText(path, "../x");
            Assert.Equal("", Language.Load(path));
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, true);
        }
    }

    [Theory]
    [InlineData("StringsSrLatn", "sr-Latn")]
    [InlineData("StringsSrCyrl", "sr-Cyrl")]
    public void TranslationsAreComplete(string file, string language)
    {
        var english = Read("Strings");
        var translated = Read(file);
        Assert.Equal(english.Keys.OrderBy(k => k), translated.Keys.OrderBy(k => k));
        Assert.All(english, e => Assert.Equal(Places(e.Value), Places(translated[e.Key])));
        var before = Strings.Culture;
        try
        {
            Strings.Culture = CultureInfo.GetCultureInfo(language);
            Assert.Equal(translated["Refresh"], Strings.Get("Refresh"));
            Assert.NotEqual(english["Refresh"], Strings.Get("Refresh"));
        }
        finally
        {
            Strings.Culture = before;
        }
    }

    private static Dictionary<string, string> Read(string file) =>
        new ResourceManager("CodeLab.Core." + file, typeof(Strings).Assembly).GetResourceSet(CultureInfo.InvariantCulture, true, false)
            .Cast<DictionaryEntry>().ToDictionary(e => (string)e.Key, e => (string)e.Value!);

    private static string Places(string text) =>
        string.Concat(Regex.Matches(text, @"\{\d\}").Cast<Match>().Select(m => m.Value).OrderBy(v => v));

    [Fact]
    public void FileOfACommentStaysInTheFolder()
    {
        var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            var folder = Directory.CreateDirectory(Path.Combine(root, "p", "Forms")).Parent!.FullName;
            File.WriteAllText(Path.Combine(root, "out.cs"), "");
            File.WriteAllText(Path.Combine(folder, "Forms", "Form1.Designer.cs"), "");
            Assert.Equal(Path.Combine(folder, "Forms", "Form1.Designer.cs"), ProjectScaffolder.PathOf(folder, "Forms/Form1.Designer.cs"));
            Assert.Null(ProjectScaffolder.PathOf(folder, "../out.cs"));
            Assert.Null(ProjectScaffolder.PathOf(folder, "gone.cs"));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
