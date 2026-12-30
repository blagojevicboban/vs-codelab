// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.Collections.Specialized;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;

namespace CodeLab.Core;

/// <summary>
/// Waits on a port of this computer until the browser brings the code (RFC 8252). A plain socket, because it needs no rights
/// from Windows; it listens only on 127.0.0.1.
/// </summary>
public sealed class LoopbackListener : IDisposable
{
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);

    public LoopbackListener()
    {
        listener.Start();
        Port = ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    public int Port { get; }

    /// <summary>The code of the first request to /callback with this state; every other request gets an error.</summary>
    public async Task<string> WaitForCodeAsync(string state, CancellationToken cancel)
    {
        using var stop = cancel.Register(listener.Stop);
        while (true)
        {
            TcpClient client;
            try
            {
                client = await listener.AcceptTcpClientAsync().ConfigureAwait(false);
            }
            catch (Exception e) when (cancel.IsCancellationRequested && e is SocketException or ObjectDisposedException or InvalidOperationException)
            {
                throw new OperationCanceledException(cancel);
            }
            using (client)
            {
                var code = await AnswerAsync(client, state).ConfigureAwait(false);
                if (code != null)
                {
                    return code;
                }
            }
        }
    }

    public void Dispose() => listener.Stop();

    private static async Task<string?> AnswerAsync(TcpClient client, string state)
    {
        try
        {
            var stream = client.GetStream();
            // A browser can open a connection and say nothing: do not wait for it for long.
            var reading = ReadHeadAsync(stream);
            if (await Task.WhenAny(reading, Task.Delay(5000)).ConfigureAwait(false) != reading)
            {
                return null;
            }
            var query = Callback(await reading.ConfigureAwait(false));
            var code = query != null && query["state"] == state ? query["code"] : null;
            var found = !string.IsNullOrEmpty(code);
            var body = Encoding.UTF8.GetBytes("<!DOCTYPE html><meta charset=\"utf-8\"><title>CodeLab</title><p style=\"font:1.2em sans-serif\">"
                + WebUtility.HtmlEncode(Strings.Get(found ? "BrowserDone" : "BrowserWrong")) + "</p>");
            var head = Encoding.ASCII.GetBytes($"HTTP/1.1 {(found ? "200 OK" : "400 Bad Request")}\r\nContent-Type: text/html; charset=utf-8\r\n"
                + $"Content-Length: {body.Length}\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nConnection: close\r\n\r\n");
            await stream.WriteAsync(head, 0, head.Length).ConfigureAwait(false);
            await stream.WriteAsync(body, 0, body.Length).ConfigureAwait(false);
            return found ? code : null;
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException or SocketException)
        {
            return null;
        }
    }

    private static async Task<string> ReadHeadAsync(Stream stream)
    {
        var data = new byte[8192];
        var length = 0;
        while (length < data.Length)
        {
            var read = await stream.ReadAsync(data, length, data.Length - length).ConfigureAwait(false);
            length += read;
            var text = Encoding.ASCII.GetString(data, 0, length);
            if (read == 0 || text.Contains("\r\n\r\n"))
            {
                return text;
            }
        }
        return Encoding.ASCII.GetString(data, 0, length);
    }

    /// <summary>The parameters of GET /callback, or null when this is another request.</summary>
    private static NameValueCollection? Callback(string head)
    {
        var parts = head.Split(new[] { "\r\n" }, 2, StringSplitOptions.None)[0].Split(' ');
        const string path = "/callback?";
        return parts.Length == 3 && parts[0] == "GET" && parts[1].StartsWith(path, StringComparison.Ordinal)
            ? HttpUtility.ParseQueryString(parts[1].Substring(path.Length)) : null;
    }
}
