// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CodeLab.Core;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Events;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.TextManager.Interop;

namespace CodeLab.VS;

/// <summary>
/// The comments of the teacher in the Error List, for the project that is open. A double click goes to the line.
/// </summary>
public sealed class TeacherComments : IDisposable
{
    private readonly ErrorListProvider list;

    private readonly AccountStore store;

    // Comments that arrive after another project was opened are not shown.
    private int request;

    public TeacherComments(IServiceProvider services, AccountStore store)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        this.store = store;
        list = new ErrorListProvider(services) { ProviderName = "CodeLab", ProviderGuid = new Guid("0d7a3c52-6a8f-4a55-9d0f-0b7a5f1c2e94") };
        SolutionEvents.OnAfterBackgroundSolutionLoadComplete += OnOpened;
        SolutionEvents.OnAfterOpenFolder += OnOpened;
        SolutionEvents.OnAfterCloseSolution += OnClosed;
        SolutionEvents.OnAfterCloseFolder += OnClosed;
    }

    public void Dispose()
    {
        SolutionEvents.OnAfterBackgroundSolutionLoadComplete -= OnOpened;
        SolutionEvents.OnAfterOpenFolder -= OnOpened;
        SolutionEvents.OnAfterCloseSolution -= OnClosed;
        SolutionEvents.OnAfterCloseFolder -= OnClosed;
        list.Dispose();
    }

    /// <summary>Read the comments for the project that is open.</summary>
    /// <returns>How many there are.</returns>
    public async Task<int> LoadAsync()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var mine = ++request;
        var folder = StudioProjects.OpenedFolder();
        var manifest = folder == null ? null : ProjectManifest.Read(folder);
        var account = manifest == null ? null : store.Accounts.FirstOrDefault(a => manifest.IsOf(a, manifest.CmId));
        if (folder == null || manifest == null || account == null)
        {
            list.Tasks.Clear();
            return 0;
        }
        var client = new MoodleClient(account.Site, account.Token);
        var comments = await client.MyCommentsAsync(manifest.CmId);
        var files = comments.Count > 0 ? (await client.GetAssignmentAsync(manifest.CmId)).Files : new List<ProjectFile>();
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (mine != request)
        {
            return 0;
        }
        list.SuspendRefresh();
        try
        {
            list.Tasks.Clear();
            foreach (var comment in comments)
            {
                list.Tasks.Add(Line(folder, comment, files.FirstOrDefault(f => f.Name == comment.FileName)?.Text));
            }
        }
        finally
        {
            list.ResumeRefresh();
        }
        return comments.Count;
    }

    /// <summary>Bring the Error List to the front, with the messages, which are often turned off there.</summary>
    public void Show()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        StudioProjects.ShowMessages();
        list.Show();
        list.BringToFront();
    }

    private static ErrorTask Line(string folder, TeacherComment comment, string? submitted)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var path = ProjectScaffolder.PathOf(folder, comment.FileName);
        var text = string.Join(" ", comment.Text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
        var line = path == null || submitted == null ? comment.Line : LineMap.Find(submitted, comment.Line, ReadShared(path) ?? submitted);
        var task = new ErrorTask
        {
            Category = TaskCategory.User,
            ErrorCategory = TaskErrorCategory.Message,
            Text = $"{comment.Teacher}: {text}",
            Document = path ?? comment.FileName,
            Line = line - 1,
        };
        if (path != null)
        {
            task.Navigate += (_, _) =>
            {
                ThreadHelper.ThrowIfNotOnUIThread();
                GoTo(path, comment.Line, submitted);
            };
        }
        return task;
    }

    private static string? ReadShared(string path)
    {
        try
        {
            using var reader = new StreamReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
            return reader.ReadToEnd();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Open the code, also of a form that has a designer, on the line as it is in the editor now.</summary>
    private static void GoTo(string path, int line, string? submitted)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        VsShellUtilities.OpenDocument(ServiceProvider.GlobalProvider, path, VSConstants.LOGVIEWID_Code, out _, out _, out var frame, out var view);
        frame?.Show();
        if (view == null || view.GetBuffer(out var buffer) != VSConstants.S_OK)
        {
            return;
        }
        ErrorHandler.ThrowOnFailure(buffer.GetLastLineIndex(out var last, out var length));
        ErrorHandler.ThrowOnFailure(buffer.GetLineText(0, 0, last, length, out var current));
        var at = Math.Min(last, (submitted == null ? line : LineMap.Find(submitted, line, current)) - 1);
        view.SetCaretPos(at, 0);
        view.CenterLines(at, 1);
        view.SendExplicitFocus();
    }

    private void OnOpened(object sender, EventArgs e) => ThreadHelper.JoinableTaskFactory.RunAsync(async () =>
    {
        try
        {
            await LoadAsync();
        }
        catch (CodeLabException)
        {
            // Without the site the project is still there; Refresh in the window says what is wrong.
        }
    }).FileAndForget("codelab/comments");

    private void OnClosed(object sender, EventArgs e)
    {
        request++;
        list.Tasks.Clear();
    }
}
