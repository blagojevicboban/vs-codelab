// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.Globalization;
using System.IO;
using System.Linq;

namespace CodeLab.Core;

/// <summary>
/// The language of the window. Visual Studio itself has no Serbian, so its language cannot say that the user wants Serbian:
/// the user chooses it, and until then the regional format of Windows decides.
/// </summary>
public static class Language
{
    /// <summary>What can be chosen; the empty one is automatic.</summary>
    public static readonly string[] Choices = { "", "en", "sr-Latn", "sr-Cyrl" };

    public static string DefaultPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CodeLabVS", "language.txt");

    /// <param name="chosen">One of the choices.</param>
    /// <param name="studio">The language of Visual Studio.</param>
    /// <param name="region">The regional format of Windows.</param>
    public static CultureInfo Resolve(string chosen, CultureInfo studio, CultureInfo region)
    {
        if (chosen.Length > 0)
        {
            return CultureInfo.GetCultureInfo(chosen);
        }
        return studio.TwoLetterISOLanguageName == "en" && region.TwoLetterISOLanguageName == "sr"
            ? CultureInfo.GetCultureInfo(region.Name.Contains("Latn") ? "sr-Latn" : "sr-Cyrl")
            : studio;
    }

    public static string Load(string path)
    {
        try
        {
            var chosen = File.Exists(path) ? File.ReadAllText(path).Trim() : "";
            return Choices.Contains(chosen) ? chosen : "";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return "";
        }
    }

    public static void Save(string path, string chosen)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, chosen);
    }
}
