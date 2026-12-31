// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using CodeLab.Core;

namespace CodeLab.Open;

/// <summary>Hands a link of the browser to Visual Studio, and starts it when it does not run.</summary>
internal static class Program
{
    /// <summary>The first start of Visual Studio on a slow computer takes long.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(3);

    /// <param name="args">The path of devenv.exe, its root suffix or an empty text, and the link: see BrowserLinks.cs.</param>
    [STAThread]
    private static int Main(string[] args)
    {
        // The link is last and there is nothing after it, so it cannot change what is started.
        if (args.Length != 3 || !OpenChannel.LooksRight(args[2]))
        {
            return 2;
        }
        if (Send(args[2], 500))
        {
            return 0;
        }
        // The user clicked again while Visual Studio starts: one start is enough, and one link too.
        using var starting = new Mutex(true, "CodeLabVS.Starting", out var first);
        if (!first)
        {
            return 0;
        }
        try
        {
            var suffix = args[1].Length > 0 ? " /rootSuffix " + args[1] : "";
            using var studio = Process.Start(new ProcessStartInfo(args[0], "/command View.CodeLab" + suffix) { UseShellExecute = false });
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or FileNotFoundException)
        {
            return Say("Visual Studio was not found. Start it once, and then try again.",
                "Visual Studio nije pronađen. Pokreni ga jednom, pa probaj ponovo.");
        }
        for (var watch = Stopwatch.StartNew(); watch.Elapsed < Patience;)
        {
            if (Send(args[2], 1000))
            {
                return 0;
            }
            Thread.Sleep(200);
        }
        return Say("CodeLab in Visual Studio does not answer. Check in Extensions that it is installed and turned on.",
            "CodeLab u Visual Studio-u ne odgovara. U meniju Extensions proveri da li je instaliran i uključen.");
    }

    private static bool Send(string link, int milliseconds)
    {
        try
        {
            using var pipe = new NamedPipeClientStream(".", OpenChannel.PipeName, PipeDirection.Out);
            pipe.Connect(milliseconds);
            // The browser gave this program the right to come to the front; Visual Studio needs it.
            if (GetNamedPipeServerProcessId(pipe.SafePipeHandle.DangerousGetHandle(), out var studio))
            {
                AllowSetForegroundWindow(studio);
            }
            var data = Encoding.ASCII.GetBytes(link);
            pipe.Write(data, 0, data.Length);
            pipe.WaitForPipeDrain();
            return true;
        }
        catch (Exception e) when (e is TimeoutException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static int Say(string english, string serbian)
    {
        var text = CultureInfo.CurrentCulture.TwoLetterISOLanguageName == "sr" ? serbian : english;
        MessageBox.Show(text, "CodeLab", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        return 1;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetNamedPipeServerProcessId(IntPtr pipe, out uint process);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AllowSetForegroundWindow(uint process);
}
