using System.IO;
using System.Security;
using Microsoft.Win32;

namespace AgentImageViewer.Services;

/// <summary>
/// Registers the viewer under HKCU\...\Run so it starts with Windows. Policy or security software may forbid access
/// to that key; the viewer then simply does not start with Windows, so access errors are reported, never thrown.
/// </summary>
public static class StartupRegistration
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "AgentImageViewer";

    private static string Command => $"\"{Environment.ProcessPath}\"";

    /// <summary>
    /// Whether the viewer is registered, whichever exe the entry points to: after the exe has moved, the old entry
    /// still starts a viewer at logon, so it must show as enabled and be removable. False when the key can't be read.
    /// </summary>
    public static bool IsEnabled => ReadCommand() is not null;

    /// <summary>
    /// Registers this exe (replacing an entry for another path) or removes the entry. Writes only when that changes
    /// something. Returns false when the key could not be written.
    /// </summary>
    public static bool SetEnabled(bool enabled)
    {
        var current = ReadCommand();
        if (enabled ? current == Command : current is null)
        {
            return true;
        }

        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath);
            if (enabled)
            {
                key.SetValue(ValueName, Command);
            }
            else
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            }

            return true;
        }
        catch (Exception ex) when (IsAccessFailure(ex))
        {
            return false;
        }
    }

    private static string? ReadCommand()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            return key?.GetValue(ValueName) as string;
        }
        catch (Exception ex) when (IsAccessFailure(ex))
        {
            return null;
        }
    }

    private static bool IsAccessFailure(Exception ex) => ex is UnauthorizedAccessException or SecurityException or IOException;
}
