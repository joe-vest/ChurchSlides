#requires -Version 7.5
<#
.SYNOPSIS
    Dev only, until the cue editor (C4.2): gives a Show an MP3 with a Cue every few seconds (C4.1 decision 11).

.DESCRIPTION
    Copies the MP3 into the Library's media/audio/ folder and sets the Show's audio: Trim Start, and a Cue for every
    slide after the first, -Every seconds apart from Trim Start. Also adds a ShowStarted -> StartAudio Action if the Show
    has none; it does nothing until the Action processor (C5.2). Close the Show's editor first. Not part of the app.

.EXAMPLE
    ./scripts/add-test-audio.ps1 -Library D:\Library -Show "River of Grace" -Mp3 C:\Music\song.mp3 -Every 4 -TrimStart 2.4
#>
param(
    [Parameter(Mandatory)][string]$Library,
    [Parameter(Mandatory)][string]$Show,
    [Parameter(Mandatory)][string]$Mp3,
    [double]$Every = 4,
    [double]$TrimStart = 0
)
$ErrorActionPreference = 'Stop'

function Read-Show([string]$path) { Get-Content -LiteralPath $path -Raw | ConvertFrom-Json -Depth 100 -DateKind String }
function Format-Time([double]$seconds) { [TimeSpan]::FromSeconds($seconds).ToString('c') }

$file = Get-ChildItem -LiteralPath (Join-Path $Library 'shows') -Filter *.json |
    Where-Object { (Read-Show $_.FullName).data.title -eq $Show } | Select-Object -First 1
if (-not $file) { throw "No Show titled '$Show' in $Library" }

$name = ([IO.Path]::GetFileNameWithoutExtension($Mp3).ToLowerInvariant() -replace '[^a-z0-9]+', '-').Trim('-') + '.mp3'
$audioFolder = Join-Path $Library 'media/audio'
New-Item -ItemType Directory -Force -Path $audioFolder | Out-Null
Copy-Item -LiteralPath $Mp3 -Destination (Join-Path $audioFolder $name) -Force

$doc = Read-Show $file.FullName
$data = $doc.data
$slides = @($data.slides)
$cues = @(for ($n = 1; $n -lt $slides.Count; $n++) {
    [ordered]@{ slideId = $slides[$n].id; position = Format-Time ($TrimStart + $n * $Every) }
})
$audio = [ordered]@{ mediaPath = "media/audio/$name"; cues = $cues }
if ($TrimStart -gt 0) { $audio.trimStart = Format-Time $TrimStart }
$data | Add-Member -NotePropertyName audio -NotePropertyValue $audio -Force

$hasStart = @($data.actions | Where-Object { $_.trigger.'$type' -eq 'showStarted' -and @($_.commands.'$type') -contains 'startAudio' }).Count -gt 0
if (-not $hasStart) {
    $start = [ordered]@{ trigger = [ordered]@{ '$type' = 'showStarted' }; delay = '00:00:00'; commands = @([ordered]@{ '$type' = 'startAudio' }) }
    $data | Add-Member -NotePropertyName actions -NotePropertyValue (@($data.actions) + $start) -Force
}

$doc | ConvertTo-Json -Depth 100 | Set-Content -LiteralPath $file.FullName -Encoding utf8NoBOM
Write-Host "$Show now plays media/audio/$name from $(Format-Time $TrimStart) with $($cues.Count) Cues every $Every s."
