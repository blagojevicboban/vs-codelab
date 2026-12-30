// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System.Net;
using System.Text.RegularExpressions;

namespace CodeLab.Core;

/// <summary>The description of an assignment as plain text: the tool window runs no HTML from the site.</summary>
public static class PlainText
{
    public static string FromHtml(string html)
    {
        var text = Regex.Replace(html, @"<(script|style)\b.*?</\1\s*>", "", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        text = Regex.Replace(text, @"\s+", " ");
        text = Regex.Replace(text, @"<li\b[^>]*>", "\n- ", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"<(br|/p|/div|/h[1-6]|/tr|/ul|/ol|/pre)\b[^>]*>", "\n", RegexOptions.IgnoreCase);
        text = WebUtility.HtmlDecode(Regex.Replace(text, "<[^>]+>", ""));
        text = Regex.Replace(text, @"[ \t\u00A0]*\n[ \t\u00A0]*", "\n");
        return Regex.Replace(text, @"\n{3,}", "\n\n").Trim();
    }
}
