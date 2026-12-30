// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;

namespace CodeLab.Core;

/// <summary>The address of a Moodle site as the user types it.</summary>
public static class SiteUrl
{
    /// <summary>
    /// The address without a slash at the end. Only HTTPS, because the token goes with every request; HTTP only on this
    /// computer, for development.
    /// </summary>
    public static string Normalize(string text)
    {
        text = (text ?? "").Trim();
        if (text.Length > 0 && text.IndexOf("://", StringComparison.Ordinal) < 0)
        {
            text = "https://" + text;
        }
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || uri.Host.Length == 0 || uri.UserInfo.Length > 0)
        {
            throw new CodeLabException(Strings.Get("ErrorAddress"));
        }
        if (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback))
        {
            throw new CodeLabException(Strings.Get("ErrorHttps"));
        }
        return uri.GetLeftPart(UriPartial.Path).TrimEnd('/');
    }
}
