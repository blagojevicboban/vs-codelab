// This file is part of CodeLab for Visual Studio.
//
// CodeLab for Visual Studio is free software: you can redistribute it and/or modify it under the terms of the GNU General
// Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any
// later version. It is distributed WITHOUT ANY WARRANTY; see <http://www.gnu.org/licenses/>.
//
// Copyright 2026 Boban Blagojević

using System;

namespace CodeLab.Core;

/// <summary>An error whose message is meant for the user.</summary>
public class CodeLabException : Exception
{
    public CodeLabException(string message, string code = "", Exception? inner = null) : base(message, inner) => Code = code;

    /// <summary>The error code of Moodle, or empty.</summary>
    public string Code { get; }

    /// <summary>The token does not work any more: the user has to connect again.</summary>
    public bool NeedsSignIn => Code is "invalidtoken" or "invalidtimedtoken";
}
