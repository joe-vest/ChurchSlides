#requires -Version 7
# Takes the user guide's pictures again, on a new sample Library (C11.6c). Windows open off screen for about a minute.
param([string]$Folder = (Join-Path (Split-Path $PSScriptRoot -Parent) 'docs/user/images'))
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
$env:CHURCHSLIDES_PICTURES = [IO.Path]::GetFullPath($Folder)
try {
    dotnet test tests/ChurchSlides.App.Tests --nologo --filter 'FullyQualifiedName~GuidePictures'
    exit $LASTEXITCODE
}
finally { Remove-Item Env:CHURCHSLIDES_PICTURES }
