// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.ComponentModel.Design;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using CodeLab.VS.UI;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.Threading;
using Task = System.Threading.Tasks.Task;

namespace CodeLab.VS;

/// <summary>The package: the command View, Other Windows, CodeLab and its window. Loaded in the background after the start, for the links of the browser.</summary>
[PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
[ProvideMenuResource("Menus.ctmenu", 1)]
[ProvideToolWindow(typeof(CodeLabToolWindow), Style = VsDockStyle.Tabbed, Window = EnvDTE.Constants.vsWindowKindSolutionExplorer)]
[ProvideAutoLoad(VSConstants.UICONTEXT.ShellInitialized_string, PackageAutoLoadFlags.BackgroundLoad)]
[ProvideBindingPath]
[Guid(PackageGuid)]
public sealed class CodeLabPackage : AsyncPackage
{
    public const string PackageGuid = "b0c7a6a1-3d1e-4f0f-9d6d-2d8a7b8f3c51";

    private static readonly CommandID ShowWindow = new(new Guid("5f7ad2ce-0f6c-47a5-8a11-7c1f0f9f5e62"), 0x0100);

    /// <summary>The comments, once the window was shown: the accounts are there.</summary>
    internal TeacherComments? Comments { get; set; }

    protected override async Task InitializeAsync(CancellationToken cancel, IProgress<ServiceProgressData> progress)
    {
        await JoinableTaskFactory.SwitchToMainThreadAsync(cancel);
        if (await GetServiceAsync(typeof(IMenuCommandService)) is OleMenuCommandService commands)
        {
            commands.AddCommand(new MenuCommand((_, _) => JoinableTaskFactory.RunAsync(
                () => ShowToolWindowAsync(typeof(CodeLabToolWindow), 0, true, DisposalToken)).FileAndForget("codelab/show"), ShowWindow));
            CommentCommands.Register(commands, () => Comments);
        }
        var suffix = "";
        if (await GetServiceAsync(typeof(SVsAppCommandLine)) is IVsAppCommandLine line
            && line.GetOption("rootSuffix", out var present, out var value) == VSConstants.S_OK && present != 0)
        {
            suffix = value ?? "";
        }
        JoinableTaskFactory.RunAsync(async () =>
        {
            await TaskScheduler.Default;
            BrowserLinks.Register(suffix);
            await BrowserLinks.ListenAsync(OpenAsync, DisposalToken);
        }).FileAndForget("codelab/links");
    }

    /// <summary>Show the window and let it open the assignment of a link.</summary>
    private async Task OpenAsync(string link)
    {
        await JoinableTaskFactory.SwitchToMainThreadAsync(DisposalToken);
        if (await ShowToolWindowAsync(typeof(CodeLabToolWindow), 0, true, DisposalToken) is CodeLabToolWindow window)
        {
            await JoinableTaskFactory.SwitchToMainThreadAsync(DisposalToken);
            System.Windows.Application.Current?.MainWindow?.Activate();
            window.Open(link);
        }
        await TaskScheduler.Default;
    }
}
