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

namespace CodeLab.Core;

/// <summary>Chooses the framework of a new C# project from what is installed, so that it runs without a download.</summary>
public static class DotNetSdk
{
    private const int Oldest = 8;

    public static string FrameworkFor(int visualStudioMajor)
    {
        var folder = Path.Combine(Environment.GetEnvironmentVariable("ProgramW6432")
            ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet", "sdk");
        return Framework(Directory.Exists(folder) ? Directory.GetDirectories(folder).Select(Path.GetFileName) : Array.Empty<string>(),
            visualStudioMajor);
    }

    /// <param name="sdks">Versions of the installed SDKs, as 9.0.100.</param>
    /// <param name="visualStudioMajor">17 for Visual Studio 2022, which does not work with .NET 10 and newer.</param>
    public static string Framework(IEnumerable<string> sdks, int visualStudioMajor)
    {
        var newest = visualStudioMajor <= 17 ? 9 : int.MaxValue;
        var major = sdks.Select(v => int.TryParse(v.Split('.')[0], out var n) ? n : 0)
            .Where(n => n >= Oldest && n <= newest).DefaultIfEmpty(Oldest).Max();
        return $"net{major}.0";
    }
}
