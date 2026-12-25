param(
    [Parameter(Mandatory = $true)]
    [string]$SourceFile,

    [Parameter(Mandatory = $true)]
    [string]$OutputFile,

    [string]$FxcPath
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path -LiteralPath $SourceFile -PathType Leaf)) {
    throw "Shader source not found: $SourceFile"
}

if ($FxcPath) {
    if (-not (Test-Path -LiteralPath $FxcPath -PathType Leaf)) {
        throw "FXC was not found at FxcPath='$FxcPath'. Set FxcPath to the full path of fxc.exe."
    }
    $compiler = (Resolve-Path -LiteralPath $FxcPath).Path
}
else {
    $windowsKitsBin = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Windows Kits\10\bin'
    $searchRoots = @($windowsKitsBin)

    if ($env:WindowsSdkDir) {
        $searchRoots += (Join-Path $env:WindowsSdkDir 'bin')
        $searchRoots += $env:WindowsSdkDir
    }

    $candidates = foreach ($root in ($searchRoots | Select-Object -Unique)) {
        foreach ($architecture in @('x64', 'x86')) {
            $pattern = Join-Path $root "*\$architecture\fxc.exe"
            Get-ChildItem -Path $pattern -File -ErrorAction SilentlyContinue
        }
    }

    $compilerInfo = $candidates |
        Sort-Object { try { [version]$_.Directory.Parent.Name } catch { [version]'0.0' } } -Descending |
        Select-Object -First 1

    if (-not $compilerInfo) {
        throw "FXC was not found under '$windowsKitsBin'. Install the Windows 10/11 SDK or set the FxcPath MSBuild property to fxc.exe."
    }

    $compiler = $compilerInfo.FullName
}

$outputDirectory = Split-Path -Parent $OutputFile
if ($outputDirectory -and -not (Test-Path -LiteralPath $outputDirectory)) {
    New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
}

& $compiler /nologo /O3 /T ps_2_0 /E main /Fo $OutputFile $SourceFile
if ($LASTEXITCODE -ne 0) {
    throw "FXC failed with exit code $LASTEXITCODE."
}

if (-not (Test-Path -LiteralPath $OutputFile -PathType Leaf)) {
    throw "FXC completed without producing the shader bytecode: $OutputFile"
}
