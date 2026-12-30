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
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;

namespace CodeLab.Core;

/// <summary>A user of a Moodle site who is connected.</summary>
public sealed class Account
{
    public string Site { get; set; } = "";
    public string SiteName { get; set; } = "";
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Token { get; set; } = "";

    /// <summary>
    /// Kept after Visual Studio closes. In a classroom many students use one Windows account, so this is what the user asks
    /// for, not the usual case.
    /// </summary>
    [JsonIgnore]
    public bool Remember { get; set; }
}

/// <summary>
/// The connected users: all of them in memory, the remembered ones also in a file that Windows encrypts for its user (DPAPI).
/// </summary>
public sealed class AccountStore
{
    private static readonly byte[] Entropy = Encoding.ASCII.GetBytes("CodeLab for Visual Studio");

    private readonly string path;

    private readonly List<Account> accounts;

    public AccountStore(string path)
    {
        this.path = path;
        accounts = Load(path);
    }

    public static string DefaultPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CodeLabVS", "accounts.dat");

    public IReadOnlyList<Account> Accounts => accounts;

    public void Add(Account account)
    {
        accounts.RemoveAll(a => Same(a, account));
        accounts.Insert(0, account);
        Save();
    }

    public void Remove(Account account)
    {
        accounts.RemoveAll(a => Same(a, account));
        Save();
    }

    private static bool Same(Account a, Account b) =>
        a.UserId == b.UserId && string.Equals(a.Site, b.Site, StringComparison.OrdinalIgnoreCase);

    private static List<Account> Load(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                return new();
            }
            var data = ProtectedData.Unprotect(File.ReadAllBytes(path), Entropy, DataProtectionScope.CurrentUser);
            var list = JsonConvert.DeserializeObject<List<Account>>(Encoding.UTF8.GetString(data)) ?? new();
            list.ForEach(a => a.Remember = true);
            return list;
        }
        catch (Exception e) when (e is CryptographicException or IOException or UnauthorizedAccessException or JsonException)
        {
            // The file is of another Windows user or broken: the user connects again.
            return new();
        }
    }

    private void Save()
    {
        var kept = accounts.Where(a => a.Remember).ToList();
        if (kept.Count == 0)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            return;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var data = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(kept));
        File.WriteAllBytes(path, ProtectedData.Protect(data, Entropy, DataProtectionScope.CurrentUser));
    }
}
