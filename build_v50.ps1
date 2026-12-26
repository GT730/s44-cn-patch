# ============================================================================
# build_v50.ps1  -  Squad44 汉化补丁 v5.0 一键构建
#   v5.0：界面重做（深浅色自适应 / Win11 风格）+ 仓库压缩可靠性修复
#
# 用法:
#   powershell -NoProfile -ExecutionPolicy Bypass -File .\build_v50.ps1
# ============================================================================
param()

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$W      = $PSScriptRoot
$TOOL   = Join-Path $W 'tools\unrealpak'
$CSC    = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$STUB   = Join-Path $W 'build\installer_stub_v50.exe'
$OUT    = Join-Path $W 'Squad44汉化补丁_v5.0_一键安装_压缩.exe'
$README = Join-Path $W 'docs\Squad44汉化补丁_v5.0_使用说明.txt'

function Step($msg) { Write-Host ''; Write-Host "=== $msg ===" -ForegroundColor Cyan }

# 资源压缩：体积明显变小时才用压缩版（已压过的 pak 会自动跳过）
function DeflateBytes([byte[]]$data) {
    $ms = New-Object IO.MemoryStream
    $ds = New-Object IO.Compression.DeflateStream($ms, [IO.Compression.CompressionMode]::Compress)
    try { $ds.Write($data, 0, $data.Length) } finally { $ds.Dispose() }
    # 前面的逗号阻止 PowerShell 展开数组（否则返回 Object[]，BinaryWriter 写不进去）
    return ,([byte[]]$ms.ToArray())
}

# ---------- 1. 编译 ----------
Step '1. 编译 stub (winexe)'
if (-not (Test-Path -LiteralPath $CSC)) { throw "找不到编译器: $CSC" }
if (-not (Test-Path -LiteralPath (Join-Path $W 'build'))) { New-Item -ItemType Directory -Path (Join-Path $W 'build') | Out-Null }
$compilerDir = Split-Path -Parent $CSC
$refs = @(
    'System.dll', 'System.Core.dll', 'System.Windows.Forms.dll',
    'System.Drawing.dll', 'System.Data.dll', 'System.Xml.dll'
) | ForEach-Object { "/r:$_" }
$refs += "/r:$(Join-Path $compilerDir 'System.IO.Compression.dll')"

& $CSC /nologo /optimize+ /target:winexe `
    "/out:$STUB" `
    "/win32icon:$(Join-Path $W 'app.ico')" `
    "/win32manifest:$(Join-Path $W 'app.manifest')" `
    $refs `
    (Join-Path $W 'Installer.cs') `
    (Join-Path $W 'CompressEngine.cs')

if ($LASTEXITCODE -ne 0) { throw "编译失败, exit=$LASTEXITCODE" }
if (-not (Test-Path -LiteralPath $STUB)) { throw '编译未产出 stub' }
Write-Host ("  stub: {0:N0} B" -f (Get-Item -LiteralPath $STUB).Length) -ForegroundColor Green

# ---------- 2. 资源清单 ----------
Step '2. 校验资源文件'
$resources = New-Object System.Collections.Generic.List[object]
$resources.Add(@{ N = 'pakchunk999-WindowsNoEditor.pak'; P = Join-Path $W 'pakchunk999-WindowsNoEditor.pak' })
$resources.Add(@{ N = 'pakchunk998-WindowsNoEditor.pak'; P = Join-Path $W 'pakchunk998-WindowsNoEditor.pak' })
foreach ($f in @(
    'UnrealPak.exe', 'UnrealPak.version', 'UnrealPak.modules',
    'UnrealPak-Core.dll', 'UnrealPak-CoreUObject.dll', 'UnrealPak-PakFile.dll',
    'UnrealPak-PakFileUtilities.dll', 'UnrealPak-DerivedDataCache.dll',
    'UnrealPak-RSA.dll', 'UnrealPak-SSL.dll', 'UnrealPak-Projects.dll',
    'UnrealPak-Analytics.dll', 'UnrealPak-BuildSettings.dll',
    'UnrealPak-Json.dll', 'UnrealPak-TraceLog.dll', 'ddc_engine.ini')) {
    $resources.Add(@{ N = $f; P = Join-Path $TOOL $f })
}
foreach ($r in $resources) {
    if (-not (Test-Path -LiteralPath $r.P)) { throw "资源缺失: $($r.P)" }
}
Write-Host ("  资源 {0} 项, 合计 {1:N0} B" -f $resources.Count,
    (($resources | ForEach-Object { (Get-Item -LiteralPath $_.P).Length }) | Measure-Object -Sum).Sum)

# ---------- 3. 流式拼装 ----------
Step '3. 流式拼装 (1MB 缓冲)'
if (Test-Path -LiteralPath $OUT) { Remove-Item -LiteralPath $OUT -Force }

$fs = New-Object IO.FileStream($OUT, [IO.FileMode]::Create, [IO.FileAccess]::Write, [IO.FileShare]::None, 1048576)
$bw = New-Object IO.BinaryWriter($fs, [Text.Encoding]::UTF8)
try {
    $sin = New-Object IO.FileStream($STUB, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::Read, 1048576)
    try { $sin.CopyTo($fs, 1048576) } finally { $sin.Dispose() }

    $bw.Write([byte[]][Text.Encoding]::ASCII.GetBytes('CNPDATA2'))
    $bw.Write([uint32]$resources.Count)

    $savedTotal = 0
    $expected   = 8 + 4          # magic + count
    foreach ($r in $resources) {
        [byte[]]$nb    = [Text.Encoding]::UTF8.GetBytes($r.N)
        [byte[]]$raw   = [IO.File]::ReadAllBytes($r.P)
        [byte[]]$store = $raw
        if ($raw.Length -le 52428800) {
            [byte[]]$z = DeflateBytes $raw
            if ($z.Length -lt ($raw.Length * 0.85)) { $store = $z }
        }
        $savedTotal += ($raw.Length - $store.Length)
        $bw.Write([uint32]$nb.Length); $bw.Write([byte[]]$nb)
        $bw.Write([int64]$store.Length)
        $bw.Write([int64]$raw.Length)
        $bw.Write([byte[]]$store)
        $expected += 4 + $nb.Length + 8 + 8 + $store.Length
        Write-Host ("    + {0,-38} {1,11:N0} -> {2,11:N0} B" -f $r.N, $raw.Length, $store.Length)
    }
    $bw.Flush()
    Write-Host ("  压缩节省: {0:N0} B ({1:N1} MB)" -f $savedTotal, ($savedTotal / 1048576)) -ForegroundColor Green
    $bw.Flush()
} finally {
    $bw.Dispose(); $fs.Dispose()
}

# ---------- 4. 校验 ----------
Step '4. 产物校验'
$fi = Get-Item -LiteralPath $OUT
$stubLen = (Get-Item -LiteralPath $STUB).Length
$expectedTotal = $stubLen + $expected
if ($fi.Length -ne $expectedTotal) {
    throw ("产物长度不符: 实际 {0:N0} B，应为 {1:N0} B（stub {2:N0} + 资源表 {3:N0}，资源数据写入不完整）" -f $fi.Length, $expectedTotal, $stubLen, $expected)
}
Write-Host ("  文件 : {0}" -f $fi.Name)
Write-Host ("  大小 : {0:N0} B ({1:N1} MB)" -f $fi.Length, ($fi.Length / 1048576))

$h = (Get-FileHash -LiteralPath $OUT -Algorithm SHA256).Hash
Write-Host ("  SHA256: {0}" -f $h)

$buf = New-Object byte[] 8
$rfs = New-Object IO.FileStream($OUT, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::Read, 1048576)
try { $rfs.Position = $stubLen; $rfs.Read($buf, 0, 8) | Out-Null } finally { $rfs.Dispose() }
$magic = [Text.Encoding]::ASCII.GetString($buf)
if ($magic -eq 'CNPDATA2') { Write-Host '  结构 : CNPDATA2 偏移 = stub 长度 OK' -ForegroundColor Green }
else { Write-Host "  结构 : 异常, 读到 '$magic'" -ForegroundColor Red }

$b0 = [IO.File]::ReadAllBytes($OUT)
if ($b0[0] -eq 0x4D -and $b0[1] -eq 0x5A) { Write-Host '  PE 头: MZ 有效 OK' -ForegroundColor Green }
else { Write-Host '  PE 头: 异常' -ForegroundColor Red }
Remove-Variable b0

# ---------- 5. 回填说明 ----------
Step '5. 回填使用说明校验信息'
if (Test-Path -LiteralPath $README) {
    $L = [System.Collections.Generic.List[string]]([IO.File]::ReadAllLines($README, [Text.Encoding]::UTF8))
    for ($i = 0; $i -lt $L.Count; $i++) {
        if ($L[$i] -like '    大小:*')   { $L[$i] = ("    大小:   {0:N1} MB ({1:N0} 字节)" -f ($fi.Length / 1048576), $fi.Length) }
        if ($L[$i] -like '    SHA256:*') { $L[$i] = "    SHA256: $h" }
    }
    [IO.File]::WriteAllLines($README, $L, (New-Object Text.UTF8Encoding($true)))
    Write-Host '  已回填 大小 / SHA256' -ForegroundColor Green
} else {
    Write-Host '  [跳过] 未找到使用说明' -ForegroundColor Yellow
}


Step '完成'
Write-Host "  产物: $OUT"
