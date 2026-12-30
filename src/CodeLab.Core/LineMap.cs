// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;

namespace CodeLab.Core;

/// <summary>
/// Finds the line of a comment in a file that was changed after it was submitted: the comment has the number of the line in
/// the submitted file.
/// </summary>
public static class LineMap
{
    /// <param name="submitted">The file the teacher read.</param>
    /// <param name="line">The line in it, from 1.</param>
    /// <param name="current">The file as it is now.</param>
    /// <returns>The line in the file as it is now, from 1.</returns>
    public static int Find(string submitted, int line, string current)
    {
        var was = Lines(submitted);
        var now = Lines(current);
        var at = line - 1;
        if (at < 0 || at >= was.Length)
        {
            return Math.Max(1, Math.Min(line, now.Length));
        }
        var shorter = Math.Min(was.Length, now.Length);
        var start = 0;
        while (start < shorter && was[start] == now[start])
        {
            start++;
        }
        if (at < start)
        {
            return line;
        }
        var end = 0;
        while (end < shorter - start && was[was.Length - 1 - end] == now[now.Length - 1 - end])
        {
            end++;
        }
        if (at >= was.Length - end)
        {
            return line + now.Length - was.Length;
        }
        // In the changed part: the nearest line with the same text, or the place where it was.
        var last = Math.Max(start, now.Length - end - 1);
        var best = -1;
        for (var i = start; i <= last && i < now.Length && was[at].Length > 0; i++)
        {
            if (now[i] == was[at] && (best < 0 || Math.Abs(i - at) < Math.Abs(best - at)))
            {
                best = i;
            }
        }
        return Math.Min(now.Length, (best >= 0 ? best : Math.Min(at, last)) + 1);
    }

    /// <summary>The lines without the spaces around them, which the editor changes when it formats the code.</summary>
    private static string[] Lines(string text) =>
        Array.ConvertAll(text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'), line => line.Trim());
}
