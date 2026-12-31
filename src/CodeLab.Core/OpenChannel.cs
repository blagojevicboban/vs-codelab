// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.Diagnostics;
using System.Linq;
using System.Security.Principal;

namespace CodeLab.Core;

/// <summary>
/// How a link of the browser gets to Visual Studio. Windows starts the small program CodeLab.Open with the link, and that one
/// hands it over through a named pipe. This file is compiled into both.
/// </summary>
public static class OpenChannel
{
    public const string Scheme = "codelab-vs";

    public const int MaxLength = 2048;

    /// <summary>
    /// One name for a user in a Windows session. Visual Studio that runs as administrator has another one: a program without
    /// those rights cannot write to its pipe.
    /// </summary>
    public static string PipeName
    {
        get
        {
            using var identity = WindowsIdentity.GetCurrent();
            using var process = Process.GetCurrentProcess();
            var elevated = new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
            return $"CodeLabVS.{identity.User}.{process.SessionId}{(elevated ? ".admin" : "")}";
        }
    }

    /// <summary>Whether a text can be a link at all; OpenLink reads what is in it.</summary>
    public static bool LooksRight(string text) => text.Length <= MaxLength && text.All(c => c > ' ' && c < 127 && c != '"')
        && text.StartsWith(Scheme + ":", StringComparison.OrdinalIgnoreCase);
}
