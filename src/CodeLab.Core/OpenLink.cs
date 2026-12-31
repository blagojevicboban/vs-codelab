// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.Globalization;
using System.Web;

namespace CodeLab.Core;

/// <summary>
/// The link behind the button on the page of an assignment: codelab-vs://open?site=...&amp;cm=...&amp;user=... Any page can
/// have such a link, so it only names an assignment. It opens nothing without an account that the user connected.
/// </summary>
public sealed class OpenLink
{
    private OpenLink(string site, int cmId, int userId)
    {
        Site = site;
        CmId = cmId;
        UserId = userId;
    }

    public string Site { get; }

    public int CmId { get; }

    /// <summary>Who was signed in in the browser. On a shared computer somebody else can be connected here.</summary>
    public int UserId { get; }

    public static OpenLink Parse(string text)
    {
        if (OpenChannel.LooksRight(text) && Uri.TryCreate(text, UriKind.Absolute, out var uri)
            && string.Equals(uri.Host, "open", StringComparison.OrdinalIgnoreCase))
        {
            var query = HttpUtility.ParseQueryString(uri.Query);
            if (Number(query["cm"], out var cm) && Number(query["user"], out var user))
            {
                return new OpenLink(SiteUrl.Normalize(query["site"] ?? ""), cm, user);
            }
        }
        throw new CodeLabException(Strings.Get("LinkBad"));
    }

    public bool IsOf(Account account) =>
        account.UserId == UserId && string.Equals(account.Site, Site, StringComparison.OrdinalIgnoreCase);

    private static bool Number(string? text, out int number) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number) && number > 0;
}
