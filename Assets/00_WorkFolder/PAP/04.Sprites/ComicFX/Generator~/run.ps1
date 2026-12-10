param([string]$OutDir, [string]$PreviewDir)
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = (Get-Content "$here\ComicGen.cs" -Raw -Encoding UTF8) + "`n" + ((Get-Content "$here\Preview.cs" -Raw -Encoding UTF8) -replace '(?m)^using [^;]+;\r?$', '')
# unique type names per run so the script can be re-run in fresh processes only; run via powershell -File
Add-Type -TypeDefinition $src -ReferencedAssemblies System.Drawing -Language CSharp
$sw = [Diagnostics.Stopwatch]::StartNew()
[ComicGen]::Run($OutDir)
"generated in $($sw.Elapsed.TotalSeconds) s"
$names = @('smoke_0','smoke_1','smoke_2','fire_0','fire_1','swoosh','sparkle','ray','ink_0','ink_1','shard_0','shard_1','shard_2','fleck','word_don','word_doka','word_baki','word_ga','word_gu','stamp_box','star')
[ComicPreview]::Run($OutDir, "$PreviewDir\preview_full.png", $names, 0.0)
[ComicPreview]::Run($OutDir, "$PreviewDir\preview_half.png", $names, 0.5)
"preview ok"
