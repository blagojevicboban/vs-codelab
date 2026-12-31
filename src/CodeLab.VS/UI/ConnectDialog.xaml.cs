// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using CodeLab.Core;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.PlatformUI;
using Microsoft.VisualStudio.Shell;
using Task = System.Threading.Tasks.Task;

namespace CodeLab.VS.UI;

/// <summary>
/// Connects a user: the browser opens the page of the site, and the answer comes back to a port of this computer, or as a
/// code the user copies.
/// </summary>
public partial class ConnectDialog : DialogWindow
{
    private CancellationTokenSource waiting = new();

    private Pkce? manual;

    /// <param name="site">The address to begin with.</param>
    /// <param name="message">Why the dialog is shown, when the user did not ask for it.</param>
    public ConnectDialog(string site, string message = "")
    {
        InitializeComponent();
        Site.Text = site;
        Status.Text = message;
        Loaded += (_, _) => Site.Focus();
        Closed += (_, _) => waiting.Cancel();
    }

    /// <summary>The user who was connected, null when the dialog was cancelled.</summary>
    public Account? Account { get; private set; }

    private static void Browse(string address) => Process.Start(new ProcessStartInfo(address) { UseShellExecute = true });

    private CancellationToken Restart()
    {
        waiting.Cancel();
        waiting = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        return waiting.Token;
    }

    private void Run(Func<CancellationToken, Task> action)
    {
        var cancel = Restart();
        ThreadHelper.JoinableTaskFactory.RunAsync(async () =>
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            try
            {
                await action(cancel);
            }
            catch (OperationCanceledException)
            {
                // Closed, started again, or nobody answered: the text of the newer action stays.
            }
            catch (Exception e) when (!ErrorHandler.IsCriticalException(e))
            {
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                Status.Text = e.Message;
            }
        }).FileAndForget("codelab/connect");
    }

    private void OnConnect(object sender, RoutedEventArgs e) => Run(async cancel =>
    {
        var site = SiteUrl.Normalize(Site.Text);
        var pkce = new Pkce();
        var state = Pkce.RandomHex(24);
        using var listener = new LoopbackListener();
        Status.Text = Strings.Get("ConnectWaiting");
        Browse(MoodleClient.AuthorizeUrl(site, pkce.Challenge, state, listener.Port));
        var code = await listener.WaitForCodeAsync(state, cancel);
        await FinishAsync(site, code, pkce, cancel);
    });

    private void OnManual(object sender, RoutedEventArgs e) => Run(_ =>
    {
        var site = SiteUrl.Normalize(Site.Text);
        manual = new Pkce();
        Manual.Visibility = Visibility.Visible;
        Status.Text = "";
        Browse(MoodleClient.AuthorizeUrl(site, manual.Challenge, "", 0));
        Code.Focus();
        return Task.CompletedTask;
    });

    private void OnUseCode(object sender, RoutedEventArgs e)
    {
        if (manual is { } pkce && Code.Text.Trim().Length > 0)
        {
            Run(cancel => FinishAsync(SiteUrl.Normalize(Site.Text), Code.Text, pkce, cancel));
        }
    }

    private async Task FinishAsync(string site, string code, Pkce pkce, CancellationToken cancel)
    {
        var token = await MoodleClient.ExchangeCodeAsync(site, code, pkce.Verifier, cancel);
        var info = await new MoodleClient(site, token).GetSiteInfoAsync(cancel);
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancel);
        Account = new Account
        {
            Site = site,
            SiteName = info.SiteName,
            UserId = info.UserId,
            FullName = info.FullName,
            Token = token,
            Remember = Remember.IsChecked == true,
        };
        DialogResult = true;
    }
}
