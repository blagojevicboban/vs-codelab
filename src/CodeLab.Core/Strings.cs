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

/// <summary>The texts of the extension, from Strings.resx and its translations.</summary>
public static class Strings
{
    private static readonly ResourceManager Manager = new("CodeLab.Core.Strings", typeof(Strings).Assembly);

    public static string Get(string key, params object[] args)
    {
        var text = Manager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
        return args.Length == 0 ? text : string.Format(CultureInfo.CurrentCulture, text, args);
    }
}
