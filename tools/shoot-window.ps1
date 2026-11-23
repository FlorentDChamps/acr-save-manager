<#
.SYNOPSIS
Saves a PNG of one window of ACR Save Manager at a set size: the README screenshots.

.DESCRIPTION
The screenshots are taken on made-up saves (fictional pseudonyms; stage, car and
calendar names are the game's own, from the catalog), never on real ones. From
the repository folder, in PowerShell:

  1. An empty folder with a short path: the app shows it, and a folder under the
     user profile would show the Windows account name:

       New-Item -ItemType Directory C:\acrsm-demo | Out-Null

  2. The demo saves, the library of rallies and the app's settings (light theme,
     the window at the Setup tab size), written by an opt-in test:

       $env:ACRSM_DEMO = "C:\acrsm-demo"
       dotnet test tests/ACRSaveManager.Tests -c Release --filter DemoFolderTests
       Remove-Item Env:ACRSM_DEMO

  3. The app next to them, so that it reads that settings file and that rallies
     folder, under the version the title bar should show:

       dotnet publish ACRSaveManager.csproj -c Release -r win-x64 --no-self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:Version=1.4.0 -o C:\acrsm-demo
       Start-Process C:\acrsm-demo\ACRSaveManager.exe

  4. One shot per view, the view set up by hand first. Windows runs no script
     by default; this lifts that for the current PowerShell window only:

       Set-ExecutionPolicy -Scope Process Bypass

       Setup tab, a row selected:
         tools\shoot-window.ps1 docs\screenshots\setup.png -Size 960,750
       the three Skoda Fabia setups selected (Ctrl+click), then View / compare,
       sections folded to taste:
         tools\shoot-window.ps1 docs\screenshots\compare.png -Size 780,826 -Title 'Compare*'
       Rally tab, "Monte Carlo winter" picked in the library:
         tools\shoot-window.ps1 docs\screenshots\rally.png -Size 960,900

  5. Close the app, then delete C:\acrsm-demo.

-Size is in the app's own units: at 100 % display scaling those are pixels, at
150 % the PNG comes out 1.5 times larger. Should the status line show the
anti-cheat warning (the game installed with one beside it), Reload in the Setup
tab brings back the line of the setups loaded. Step 2 writes into an empty folder
or into one it wrote before, and nowhere else.

.PARAMETER Out
The PNG to write, relative to the current folder.

.PARAMETER Size
Width and height of the window, in the app's units.

.PARAMETER Title
Which window of the app, as a -like pattern on its title.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true, Position = 0)] [string] $Out,
    [int[]] $Size = @(960, 750),
    [string] $Title = 'ACR Save Manager*'
)
$ErrorActionPreference = 'Stop'
if ($Size.Count -ne 2) { throw '-Size takes a width and a height, e.g. -Size 960,750.' }

Add-Type -AssemblyName System.Drawing
Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

public static class ShotWindow
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }

    private delegate bool EnumProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc proc, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int max);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int command);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")] private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hWnd, int attribute, out RECT rect, int size);

    private const int SwRestore = 9;
    private const uint SwpNoZOrder = 0x0004;
    private const int DwmExtendedFrameBounds = 9;

    /// <summary>Physical pixels everywhere: per-monitor aware, as the process allows, and this thread at least.</summary>
    public static void DpiAware()
    {
        IntPtr perMonitorV2 = new IntPtr(-4);
        SetProcessDpiAwarenessContext(perMonitorV2);
        SetThreadDpiAwarenessContext(perMonitorV2);
    }

    /// <summary>The visible top-level windows of a process.</summary>
    public static IntPtr[] Windows(int processId)
    {
        List<IntPtr> found = new List<IntPtr>();
        EnumWindows(delegate (IntPtr hWnd, IntPtr lParam)
        {
            uint pid;
            GetWindowThreadProcessId(hWnd, out pid);
            if (pid == processId && IsWindowVisible(hWnd)) found.Add(hWnd);
            return true;
        }, IntPtr.Zero);
        return found.ToArray();
    }

    public static string Title(IntPtr hWnd)
    {
        StringBuilder text = new StringBuilder(512);
        GetWindowText(hWnd, text, text.Capacity);
        return text.ToString();
    }

    /// <summary>What shows on screen of the window: its frame bounds, without any invisible resize border.</summary>
    public static RECT Bounds(IntPtr hWnd)
    {
        RECT rect;
        if (DwmGetWindowAttribute(hWnd, DwmExtendedFrameBounds, out rect, Marshal.SizeOf(typeof(RECT))) != 0)
            GetWindowRect(hWnd, out rect);
        return rect;
    }

    /// <summary>
    /// The window restored, at (40, 40) on the primary screen, its visible part
    /// sized to <paramref name="width"/> x <paramref name="height"/> in its own
    /// units (1/96 inch), and in front.
    /// </summary>
    public static void Place(IntPtr hWnd, int width, int height)
    {
        ShowWindow(hWnd, SwRestore);
        double scale = GetDpiForWindow(hWnd) / 96.0;
        int w = (int)Math.Round(width * scale), h = (int)Math.Round(height * scale);
        SetWindowPos(hWnd, IntPtr.Zero, 40, 40, w, h, SwpNoZOrder);
        // a window with an invisible border is that much larger than what shows
        RECT outer, shown;
        GetWindowRect(hWnd, out outer);
        shown = Bounds(hWnd);
        int extraW = (outer.Right - outer.Left) - (shown.Right - shown.Left);
        int extraH = (outer.Bottom - outer.Top) - (shown.Bottom - shown.Top);
        if (extraW != 0 || extraH != 0)
            SetWindowPos(hWnd, IntPtr.Zero, 40 - (shown.Left - outer.Left), 40 - (shown.Top - outer.Top), w + extraW, h + extraH, SwpNoZOrder);
        SetForegroundWindow(hWnd);
    }
}
'@

$process = Get-Process ACRSaveManager -ErrorAction SilentlyContinue | Sort-Object StartTime -Descending | Select-Object -First 1
if (-not $process) { throw 'ACR Save Manager is not running: start it first (Start-Process C:\acrsm-demo\ACRSaveManager.exe).' }

[ShotWindow]::DpiAware()
$window = [ShotWindow]::Windows($process.Id) | Where-Object { [ShotWindow]::Title($_) -like $Title } | Select-Object -First 1
if (-not $window) {
    $titles = ([ShotWindow]::Windows($process.Id) | ForEach-Object { "'" + [ShotWindow]::Title($_) + "'" }) -join ', '
    throw "No window of ACR Save Manager has a title like '$Title'. Its windows: $titles"
}

[ShotWindow]::Place($window, $Size[0], $Size[1])
Start-Sleep -Milliseconds 800   # the layout and the rendering catch up with the new size

$bounds = [ShotWindow]::Bounds($window)
$bitmap = New-Object System.Drawing.Bitmap ($bounds.Right - $bounds.Left), ($bounds.Bottom - $bounds.Top)
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
try {
    $graphics.CopyFromScreen($bounds.Left, $bounds.Top, 0, 0, $bitmap.Size)
    # PowerShell's own resolution: from a \\wsl.localhost folder, (Get-Location).Path
    # carries a "Microsoft.PowerShell.Core\FileSystem::" prefix .NET cannot read.
    $path = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out)
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    Write-Host "$path ($($bitmap.Width) x $($bitmap.Height))"
}
finally {
    $graphics.Dispose()
    $bitmap.Dispose()
}
