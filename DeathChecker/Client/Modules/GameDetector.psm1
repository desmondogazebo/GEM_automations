function Get-GameWindow {
    param(
        [Parameter(Mandatory)][string[]]$ProcessNames,
        [string]$Executable
    )

    if (-not [string]::IsNullOrWhiteSpace($Executable)) {
        $configuredExecutable = $Executable.Trim().Trim('"')
        $processes = Get-Process -ErrorAction SilentlyContinue |
            Where-Object { $_.MainWindowHandle -ne 0 }

        foreach ($process in $processes) {
            if (Test-Path -LiteralPath $configuredExecutable -ErrorAction SilentlyContinue) {
                try {
                    $processPath = $process.MainModule.FileName
                    if ([IO.Path]::GetFullPath($processPath) -ieq
                        [IO.Path]::GetFullPath($configuredExecutable)) {
                        return $process
                    }
                } catch {}
                continue
            }

            $expectedName = [IO.Path]::GetFileNameWithoutExtension($configuredExecutable)
            if ($process.ProcessName -ieq $expectedName) {
                return $process
            }
        }
        return $null
    }

    foreach ($name in $ProcessNames) {
        $process = Get-Process -Name ([IO.Path]::GetFileNameWithoutExtension($name)) `
            -ErrorAction SilentlyContinue |
            Where-Object { $_.MainWindowHandle -ne 0 } |
            Select-Object -First 1
        if ($process) {
            return $process
        }
    }
    return $null
}

Export-ModuleMember -Function Get-GameWindow
