// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.IO;
using EnvDTE;
using EnvDTE80;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;

namespace CodeLab.VS;

/// <summary>What the extension asks of Visual Studio itself: open and close projects, save files.</summary>
internal static class StudioProjects
{
    private static DTE Dte
    {
        get
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            return (DTE)Package.GetGlobalService(typeof(DTE)) ?? throw new InvalidOperationException("DTE");
        }
    }

    /// <summary>17 for Visual Studio 2022, 18 for 2026.</summary>
    public static int Major
    {
        get
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            return int.TryParse(Dte.Version.Split('.')[0], out var major) ? major : 17;
        }
    }

    /// <summary>
    /// Open a solution or a folder, and the main program in the editor. Visual Studio asks about files that are not saved, and
    /// nothing changes when the user cancels there.
    /// </summary>
    public static void Open(string path, string mainFile)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var solution = (IVsSolution)(Package.GetGlobalService(typeof(SVsSolution)) ?? throw new InvalidOperationException("SVsSolution"));
        var folder = Directory.Exists(path);
        solution.GetSolutionInfo(out var openedFolder, out var openedFile, out _);
        var already = string.Equals((folder ? openedFolder : openedFile)?.TrimEnd('\\'), path.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
        if (!already)
        {
            // The command File.OpenProject does nothing, without an error, while another solution is open.
            if (!string.IsNullOrEmpty(openedFolder))
            {
                var closed = solution.CloseSolutionElement((uint)__VSSLNSAVEOPTIONS.SLNSAVEOPT_PromptSave, null, 0);
                if (closed is VSConstants.OLE_E_PROMPTSAVECANCELLED or VSConstants.E_ABORT)
                {
                    return;
                }
                ErrorHandler.ThrowOnFailure(closed);
            }
            if (folder)
            {
                Dte.ExecuteCommand("File.OpenFolder", "\"" + path + "\"");
            }
            else
            {
                ErrorHandler.ThrowOnFailure(solution.OpenSolutionFile(0, path));
            }
        }
        if (File.Exists(mainFile))
        {
            Dte.ItemOperations.OpenFile(mainFile);
        }
    }

    public static void SaveAll()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        Dte.ExecuteCommand("File.SaveAll");
    }

    /// <summary>The folder of the solution that is open, or the folder that is open without one.</summary>
    public static string? OpenedFolder()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return Package.GetGlobalService(typeof(SVsSolution)) is IVsSolution solution
            && solution.GetSolutionInfo(out var folder, out _, out _) == VSConstants.S_OK && !string.IsNullOrEmpty(folder)
            ? folder.TrimEnd('\\') : null;
    }

    public static void ShowMessages()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        ((DTE2)Dte).ToolWindows.ErrorList.ShowMessages = true;
    }

    /// <summary>The file in the editor, its text and the line of the cursor, or null when there is no code in front.</summary>
    public static (string Path, string Text, int Line)? Caret()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var document = Dte.ActiveDocument;
        if (document?.Object("TextDocument") is not TextDocument text)
        {
            return null;
        }
        return (document.FullName, text.StartPoint.CreateEditPoint().GetText(text.EndPoint), text.Selection.TopPoint.Line);
    }

    public static void Say(string text)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        Dte.StatusBar.Text = text;
    }

    /// <summary>Close the solution when it is in this folder, so that its files can be replaced.</summary>
    public static void CloseIfIn(string folder)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var open = Dte.Solution?.FullName;
        if (!string.IsNullOrEmpty(open) && (open + "\\").StartsWith(folder + "\\", StringComparison.OrdinalIgnoreCase))
        {
            Dte.Solution!.Close(true);
        }
    }
}
