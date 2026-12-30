// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System.Globalization;
using System.Resources;

namespace CodeLab.Core;

/// <summary>
/// The texts of the extension. The translations are in this assembly and not in satellites: Visual Studio gives the satellite it
/// loaded first also for another language.
/// </summary>
public static class Strings
{
    private static readonly ResourceManager English = Texts("Strings");

    private static readonly ResourceManager SerbianLatin = Texts("StringsSrLatn");

    private static readonly ResourceManager SerbianCyrillic = Texts("StringsSrCyrl");

    /// <summary>The language of the texts, see Language.</summary>
    public static CultureInfo Culture { get; set; } = CultureInfo.CurrentUICulture;

    public static string Get(string key, params object[] args)
    {
        var texts = Culture.Name switch { "sr-Latn" => SerbianLatin, "sr-Cyrl" => SerbianCyrillic, _ => English };
        var text = texts.GetString(key, CultureInfo.InvariantCulture) ?? key;
        return args.Length == 0 ? text : string.Format(CultureInfo.CurrentCulture, text, args);
    }

    private static ResourceManager Texts(string name) => new("CodeLab.Core." + name, typeof(Strings).Assembly);
}
