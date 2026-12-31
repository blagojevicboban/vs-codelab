// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Controls;
using CodeLab.Core;
using Microsoft.VisualStudio.Imaging;
using Microsoft.VisualStudio.Shell;

namespace CodeLab.VS.UI;

/// <summary>The window with the assignments.</summary>
[Guid("e4b1f7f2-8f5c-4d0c-a8de-6f1f4c0a9b37")]
public sealed class CodeLabToolWindow : ToolWindowPane
{
    private readonly AccountStore store = new(AccountStore.DefaultPath);

    // Visual Studio takes Content only once, so another language replaces what is inside this one.
    private readonly ContentControl host = new() { Focusable = false };

    private TeacherComments? comments;

    public CodeLabToolWindow() : base(null)
    {
        Caption = "CodeLab";
        BitmapImageMoniker = KnownMonikers.CodeDefinitionWindow;
    }

    protected override void Initialize()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        base.Initialize();
        comments = new TeacherComments(this, store);
        if (Package is CodeLabPackage package)
        {
            package.Comments = comments;
        }
        Content = host;
        ShowIn(Language.Load(Language.DefaultPath));
    }

    /// <summary>Open the assignment of a link of the browser.</summary>
    public void Open(string link) => ((AssignmentsControl)host.Content).Open(link);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            comments?.Dispose();
        }
        base.Dispose(disposing);
    }

    /// <summary>The texts are read when the window is made, so another language makes it again; the accounts stay.</summary>
    private void ShowIn(string language)
    {
        Strings.Culture = Language.Resolve(language, CultureInfo.CurrentUICulture, CultureInfo.CurrentCulture);
        host.Content = new AssignmentsControl(store, comments!, language, chosen =>
        {
            Language.Save(Language.DefaultPath, chosen);
            ShowIn(chosen);
        });
    }
}
