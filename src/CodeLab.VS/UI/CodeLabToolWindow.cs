// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System.Runtime.InteropServices;
using Microsoft.VisualStudio.Imaging;
using Microsoft.VisualStudio.Shell;

namespace CodeLab.VS.UI;

/// <summary>The window with the assignments.</summary>
[Guid("e4b1f7f2-8f5c-4d0c-a8de-6f1f4c0a9b37")]
public sealed class CodeLabToolWindow : ToolWindowPane
{
    public CodeLabToolWindow() : base(null)
    {
        Caption = "CodeLab";
        BitmapImageMoniker = KnownMonikers.CodeDefinitionWindow;
        Content = new AssignmentsControl();
    }
}
