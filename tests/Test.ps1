$ErrorActionPreference = "Stop"
$framework = Join-Path $env:windir "Microsoft.NET\Framework64\v4.0.30319"
$root = Split-Path $PSScriptRoot
$out = Join-Path $PSScriptRoot "out\fake tools"
New-Item -ItemType Directory -Path $out -Force | Out-Null
& "$framework\MSBuild.exe" "$root\FLUX.csproj" /nologo /v:q
if ($LASTEXITCODE) { throw "FLUX build failed" }
Copy-Item -LiteralPath "$root\bin\FLUX.exe" -Destination $out -Force
& "$framework\csc.exe" /nologo "/out:$out\adb.exe" "$PSScriptRoot\FakeTool.cs"
if ($LASTEXITCODE) { throw "Test tool build failed" }
Copy-Item -LiteralPath "$out\adb.exe" -Destination "$out\scrcpy.exe" -Force
New-Item -ItemType File -Path "$out\scrcpy-server" -Force | Out-Null
& "$framework\csc.exe" /nologo "/reference:$out\FLUX.exe" "/out:$out\Checks.exe" "$PSScriptRoot\Checks.cs"
if ($LASTEXITCODE) { throw "Test build failed" }
& "$out\Checks.exe"
if ($LASTEXITCODE) { throw "Checks failed" }
$refs = @("WindowsBase", "PresentationCore", "PresentationFramework") | ForEach-Object { "/reference:$framework\WPF\$_.dll" }
& "$framework\csc.exe" /nologo @refs /reference:System.Xaml.dll "/reference:$out\FLUX.exe" "/out:$out\Interface.exe" "$PSScriptRoot\Interface.cs"
if ($LASTEXITCODE) { throw "Interface test build failed" }
& "$out\Interface.exe"
if ($LASTEXITCODE) { throw "Interface checks failed" }
