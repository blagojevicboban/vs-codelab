// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.Security.Cryptography;
using System.Text;

namespace CodeLab.Core;

/// <summary>The secret of one sign-in and its hash (RFC 7636, S256).</summary>
public sealed class Pkce
{
    public Pkce() : this(RandomText(32))
    {
    }

    public Pkce(string verifier)
    {
        Verifier = verifier;
        using var sha = SHA256.Create();
        Challenge = Base64Url(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
    }

    public string Verifier { get; }

    public string Challenge { get; }

    /// <summary>Random text in base64url.</summary>
    public static string RandomText(int bytes) => Base64Url(RandomBytes(bytes));

    /// <summary>Random letters and digits, which is all the page of Moodle takes for the state.</summary>
    public static string RandomHex(int bytes) => BitConverter.ToString(RandomBytes(bytes)).Replace("-", "").ToLowerInvariant();

    private static byte[] RandomBytes(int count)
    {
        var data = new byte[count];
        using var random = RandomNumberGenerator.Create();
        random.GetBytes(data);
        return data;
    }

    private static string Base64Url(byte[] data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
