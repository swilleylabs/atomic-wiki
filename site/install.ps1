# Installs the latest `atomic` release. Doesn't need .NET. Run it again to upgrade.
#
#   irm https://atomic.wiki/install.ps1 | iex
#
# Installs to %LOCALAPPDATA%\Programs\atomic. Set $env:ATOMIC_INSTALL_DIR to use another folder.
#
# Works in Windows PowerShell 5.1 and later. Keep this file plain ASCII. It runs in the
# user's own session, so it throws rather than exits, and the block keeps settings local.
& {
    $ErrorActionPreference = 'Stop'
    # The progress bar makes downloads very slow in Windows PowerShell.
    $ProgressPreference = 'SilentlyContinue'
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12

    if ($env:OS -ne 'Windows_NT') {
        throw 'This script is for Windows. On macOS or Linux, run: curl -fsSL https://atomic.wiki/install.sh | sh'
    }

    $baseUrl = 'https://github.com/swilleylabs/atomic-wiki/releases/latest/download'
    $archive = 'atomic-win-x64.zip'
    $installDir = if ($env:ATOMIC_INSTALL_DIR) { $env:ATOMIC_INSTALL_DIR } else { Join-Path $env:LOCALAPPDATA 'Programs\atomic' }
    $exe = Join-Path $installDir 'atomic.exe'

    $tmp = Join-Path ([IO.Path]::GetTempPath()) "atomic-$([Guid]::NewGuid())"
    New-Item -ItemType Directory -Path $tmp | Out-Null
    try {
        Write-Host "Downloading $archive..."
        $zip = Join-Path $tmp $archive
        $checksums = Join-Path $tmp 'checksums.txt'
        Invoke-WebRequest "$baseUrl/$archive" -OutFile $zip -UseBasicParsing
        Invoke-WebRequest "$baseUrl/checksums.txt" -OutFile $checksums -UseBasicParsing

        $expected = Get-Content $checksums |
            ForEach-Object { , ($_ -split '\s+') } |
            Where-Object { $_[1] -eq $archive } |
            ForEach-Object { $_[0] }
        if (-not $expected) { throw "checksums.txt has no entry for $archive" }
        $actual = (Get-FileHash $zip -Algorithm SHA256).Hash
        if ($actual -ne $expected) { throw "Checksum mismatch for ${archive}: expected $expected, got $actual" }

        Expand-Archive $zip -DestinationPath $tmp
        New-Item -ItemType Directory -Force -Path $installDir | Out-Null
        try {
            Copy-Item (Join-Path $tmp 'atomic.exe') $exe -Force
        } catch {
            throw "Couldn't write $exe. If atomic is running (for example as an MCP server), stop it and try again. $_"
        }
    } finally {
        Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue
    }

    $installed = & $exe --version
    if ($LASTEXITCODE -ne 0) { throw "$exe was installed but doesn't run" }
    Write-Host "Installed $installed to $exe"

    # Read the raw value: the usual API expands entries like %USERPROFILE%, and saving that would freeze them.
    $key = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey('Environment')
    try {
        $userPath = [string]$key.GetValue('Path', '', [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
        $entries = @($userPath -split ';' | Where-Object { $_ })
        $expanded = $entries | ForEach-Object { [Environment]::ExpandEnvironmentVariables($_).TrimEnd('\') }
        if ($expanded -notcontains $installDir.TrimEnd('\')) {
            $key.SetValue('Path', (($entries + $installDir) -join ';'), [Microsoft.Win32.RegistryValueKind]::ExpandString)
            # Clearing an unused variable through the API tells running programs the environment changed.
            [Environment]::SetEnvironmentVariable('ATOMIC_PATH_REFRESH', $null, 'User')
            Write-Host "Added $installDir to your PATH. Other open terminals need restarting to see it."
        }
    } finally {
        $key.Close()
    }
    if (($env:Path -split ';') -notcontains $installDir) { $env:Path = "$env:Path;$installDir" }

    Write-Host 'Get started with: atomic help'
}
