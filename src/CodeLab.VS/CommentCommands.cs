// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.ComponentModel.Design;
using System.Linq;
using CodeLab.Core;
using CodeLab.VS.UI;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Task = System.Threading.Tasks.Task;

namespace CodeLab.VS;

/// <summary>The commands of a teacher in the menu of the code: comment on a line of the project of a student.</summary>
internal static class CommentCommands
{
    private static readonly Guid Commands = new("5f7ad2ce-0f6c-47a5-8a11-7c1f0f9f5e62");

    public static void Register(OleMenuCommandService service, Func<TeacherComments?> comments)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        Add(service, 0x0101, "CommentAdd", comments, place => true, AddAsync);
        Add(service, 0x0102, "CommentDelete", comments, place => place.Comments.Count > 0, DeleteAsync);
    }

    private static void Add(OleMenuCommandService service, int id, string text, Func<TeacherComments?> comments,
        Func<CommentPlace, bool> shown, Func<TeacherComments, CommentPlace, Task> action)
    {
        var command = new OleMenuCommand((_, _) =>
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            if (comments() is { } list && list.PlaceAtCaret() is { } place && shown(place))
            {
                ThreadHelper.JoinableTaskFactory.RunAsync(() => RunAsync(() => action(list, place))).FileAndForget("codelab/comment");
            }
        }, new CommandID(Commands, id));
        command.BeforeQueryStatus += (_, _) =>
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            command.Visible = command.Enabled = comments()?.PlaceAtCaret() is { } place && shown(place);
            command.Text = Strings.Get(text);
        };
        service.AddCommand(command);
    }

    private static async Task RunAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception e) when (!ErrorHandler.IsCriticalException(e))
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            Message(e.Message, OLEMSGICON.OLEMSGICON_WARNING, OLEMSGBUTTON.OLEMSGBUTTON_OK);
            if (e is not CodeLabException)
            {
                ActivityLog.TryLogError("CodeLab", e.ToString());
            }
        }
    }

    private static async Task AddAsync(TeacherComments comments, CommentPlace place)
    {
        // The line of the file Moodle has: the teacher may have changed the code here, to try something.
        var submission = await comments.ReadAsync(place);
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (submission.LastModified != place.Project.Manifest.LastModified)
        {
            throw new CodeLabException(Strings.Get("CommentOld"));
        }
        var file = submission.Files.FirstOrDefault(f => f.Name == place.FileName)
            ?? throw new CodeLabException(Strings.Get("CommentNoFile"));
        var line = LineMap.Find(place.Text, place.Line, file.Text);
        var dialog = new CommentDialog(submission.FullName, place.FileName, line, file.Text.Split('\n')[line - 1].Trim());
        while (dialog.ShowModal() == true)
        {
            try
            {
                await comments.AddAsync(place, line, dialog.Comment);
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                StudioProjects.Say(Strings.Get("CommentSaved"));
                return;
            }
            catch (CodeLabException e)
            {
                // The text the teacher wrote is not lost.
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                dialog = new CommentDialog(dialog, e.Message);
            }
        }
    }

    private static async Task DeleteAsync(TeacherComments comments, CommentPlace place)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var texts = place.Comments.Select(c => $"{c.Teacher}: {c.Text}");
        var question = Strings.Get("CommentDeleteAsk") + "\n\n" + string.Join("\n\n", texts);
        if (Message(question, OLEMSGICON.OLEMSGICON_QUERY, OLEMSGBUTTON.OLEMSGBUTTON_YESNO) == (int)VSConstants.MessageBoxResult.IDYES)
        {
            await comments.DeleteAsync(place);
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            StudioProjects.Say(Strings.Get("CommentDeleted"));
        }
    }

    private static int Message(string text, OLEMSGICON icon, OLEMSGBUTTON buttons)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return VsShellUtilities.ShowMessageBox(ServiceProvider.GlobalProvider, text, "CodeLab", icon, buttons,
            OLEMSGDEFBUTTON.OLEMSGDEFBUTTON_FIRST);
    }
}
