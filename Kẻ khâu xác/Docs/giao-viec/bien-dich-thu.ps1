# Biên dịch thử Core, Game và Tests bằng trình biên dịch của Unity, không cần đóng Unity.
# Kết quả nằm trong thư mục tạm, không ghi gì vào dự án.
$root = Split-Path (Split-Path $PSScriptRoot)
$k = "$root\Assets\KeKhauXac"
$out = "$env:TEMP\kekhauxac-bien-dich"
New-Item -ItemType Directory -Force $out | Out-Null
$data = "C:\Program Files\Unity\Hub\Editor\6000.3.18f1\Editor\Data"
$dotnet = "$data\NetCoreRuntime\dotnet.exe"
$csc = "$data\DotNetSdkRoslyn\csc.dll"
$base = @("-nologo", "-target:library", "-langversion:9", "-nostdlib", "-r:$data\NetStandard\ref\2.1.0\netstandard.dll")
$unity = @(Get-ChildItem "$data\Managed\UnityEngine\*.dll" | ForEach-Object { "-r:$($_.FullName)" })
$unity += "UnityEngine.UI", "Unity.InputSystem" | ForEach-Object { "-r:$root\Library\ScriptAssemblies\$_.dll" }
$unity += Get-ChildItem "$data\NetStandard\compat\2.1.0\shims\netfx\*.dll" | ForEach-Object { "-r:$($_.FullName)" }
$nunit = Get-ChildItem -LiteralPath "$root\Library\PackageCache" -Recurse -Filter nunit.framework.dll | Select-Object -First 1
$script:failed = 0

function Build-Part($name, $folder, $refs) {
    & $dotnet $csc $base $refs "-out:$out\$name.dll" (Get-ChildItem -LiteralPath $folder -Filter *.cs | ForEach-Object FullName)
    if ($LASTEXITCODE -eq 0) { "${name}: đạt" } else { "${name}: LỖI"; $script:failed = 1 }
}

$core = "-r:$out\KeKhauXac.Core.dll"
Build-Part "KeKhauXac.Core" "$k\Scripts\Core" @()
Build-Part "KeKhauXac.Game" "$k\Scripts\Game" ($unity + $core)
Build-Part "KeKhauXac.Tests" "$k\Tests" ($unity + $core + "-r:$out\KeKhauXac.Game.dll" + "-r:$($nunit.FullName)")
exit $script:failed
