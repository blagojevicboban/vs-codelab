// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CodeLab.Core;
using Microsoft.VisualStudio.Shell;
using Microsoft.Win32;
using Task = System.Threading.Tasks.Task;

namespace CodeLab.VS;

/// <summary>The links of the browser that open an assignment here: see OpenChannel.</summary>
internal static class BrowserLinks
{
    private const string Helper = "CodeLab.Open.exe";

    /// <summary>
    /// Tell Windows what to start for a link, for this Windows user. The program is copied out of the extension, whose folder
    /// gets another name with every update.
    /// </summary>
    /// <param name="suffix">The root suffix of an experimental instance, or an empty text.</param>
    public static void Register(string suffix)
    {
        try
        {
            var source = Path.Combine(Path.GetDirectoryName(typeof(BrowserLinks).Assembly.Location)!, Helper);
            var target = Path.Combine(Path.GetDirectoryName(AccountStore.DefaultPath)!, Helper);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            if (!File.Exists(target) || !File.ReadAllBytes(source).SequenceEqual(File.ReadAllBytes(target)))
            {
                File.Copy(source, target, true);
            }
            using var process = Process.GetCurrentProcess();
            using var scheme = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + OpenChannel.Scheme);
            scheme.SetValue("", "URL:CodeLab for Visual Studio");
            scheme.SetValue("URL Protocol", "");
            using var command = scheme.CreateSubKey(@"shell\open\command");
            command.SetValue("", $"\"{target}\" \"{process.MainModule.FileName}\" \"{suffix}\" \"%1\"");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            // The rest works without the links.
            ActivityLog.TryLogError("CodeLab", e.ToString());
        }
    }

    /// <summary>Wait for links until Visual Studio closes. Only programs of this Windows user can send them.</summary>
    public static async Task ListenAsync(Func<string, Task> open, CancellationToken cancel)
    {
        var name = OpenChannel.PipeName;
        while (!cancel.IsCancellationRequested)
        {
            try
            {
                string link;
                using (var pipe = Pipe(name))
                {
                    await pipe.WaitForConnectionAsync(cancel);
                    link = await ReadAsync(pipe, cancel);
                }
                if (OpenChannel.LooksRight(link))
                {
                    await open(link);
                }
            }
            catch (OperationCanceledException)
            {
                // Visual Studio closes, or the program at the other side sent nothing.
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                ActivityLog.TryLogError("CodeLab", e.ToString());
                await Task.Delay(TimeSpan.FromSeconds(5), CancellationToken.None);
            }
        }
    }

    private static NamedPipeServerStream Pipe(string name)
    {
        using var identity = WindowsIdentity.GetCurrent();
        var security = new PipeSecurity();
        security.AddAccessRule(new PipeAccessRule(identity.User, PipeAccessRights.FullControl, AccessControlType.Allow));
        // Every running Visual Studio listens; Windows gives the link to one of them.
        return new NamedPipeServerStream(name, PipeDirection.In, NamedPipeServerStream.MaxAllowedServerInstances,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous, OpenChannel.MaxLength, 0, security);
    }

    private static async Task<string> ReadAsync(Stream pipe, CancellationToken cancel)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(TimeSpan.FromSeconds(5));
        var data = new byte[OpenChannel.MaxLength + 1];
        var length = 0;
        int read;
        while (length < data.Length && (read = await pipe.ReadAsync(data, length, data.Length - length, limit.Token)) > 0)
        {
            length += read;
        }
        return Encoding.ASCII.GetString(data, 0, length);
    }
}
