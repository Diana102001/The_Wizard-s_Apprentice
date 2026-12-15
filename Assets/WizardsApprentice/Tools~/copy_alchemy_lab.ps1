# Copies the Alchemy Lab props (meshes, textures, materials, prefabs, sounds) into your Unity 6 project.
# Usage (PowerShell):
#   .\copy_alchemy_lab.ps1 -Lab "C:\path\to\VRAlchemyLab" -Project "C:\path\to\YourUnityProject"
# .meta files are copied too, so materials and prefabs keep their links.
param(
  [Parameter(Mandatory=$true)][string]$Lab,
  [Parameter(Mandatory=$true)][string]$Project
)
$src = Join-Path $Lab "Assets"
$dst = Join-Path $Project "Assets\AlchemyLab"
if (-not (Test-Path (Join-Path $src "Graph"))) { Write-Error "Not the VRAlchemyLab folder: $Lab"; exit 1 }

# Real files, not Git LFS pointers?
$probe = Get-ChildItem (Join-Path $src "Graph\Textures") -Filter *.tga | Select-Object -First 1
if ($probe -and $probe.Length -lt 1000) { Write-Error "Textures are Git LFS pointers. Run 'git lfs install' then 'git lfs pull' inside $Lab"; exit 1 }

$folders = @("Graph\Meshes", "Graph\Textures", "Graph\Materials", "Graph\Prefabs", "Graph\Animation", "Audio")
foreach ($f in $folders) {
  $from = Join-Path $src $f
  if (-not (Test-Path $from)) { continue }
  $to = Join-Path $dst $f
  New-Item -ItemType Directory -Force -Path $to | Out-Null
  robocopy $from $to /E /NFL /NDL /NJH /NJS /XD "Shaders" "CustomRenderTexture" /XF "ControllerLeft.prefab*" "ControllerRight.prefab*" "Shaders.meta" "CustomRenderTexture.meta" | Out-Null
  Write-Host "copied $f"
}
Write-Host "`nDone. Open Unity, then: Tools > Wizard's Apprentice > Alchemy Lab > 1. Convert HDRP materials to URP"
