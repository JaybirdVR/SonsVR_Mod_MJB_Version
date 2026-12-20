[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)] [string] $SourceProject,
    [Parameter(Mandatory = $true)] [string] $DestinationProject,
    [switch] $Resume
)

$keepExtensions = @(
    '.controller', '.cs', '.guiskin', '.json', '.lighting', '.mat', '.meta',
    '.overridecontroller', '.physicmaterial', '.prefab', '.shader',
    '.shadervariants', '.terrainlayer', '.txt', '.unity', '.xml'
)

$source = (Resolve-Path -LiteralPath $SourceProject).Path
if ((Test-Path -LiteralPath $DestinationProject) -and -not $Resume) {
    throw "Destination already exists: $DestinationProject. Choose a new empty destination, or use -Resume to continue an interrupted copy."
}

New-Item -ItemType Directory -Path $DestinationProject -Force | Out-Null
$manifest = New-Object System.Collections.Generic.List[string]
$copiedCount = 0
$copiedBytes = [long]0
$skippedCount = 0
$skippedBytes = [long]0

Get-ChildItem -LiteralPath $source -Recurse -File | ForEach-Object {
    $relative = $_.FullName.Substring($source.Length).TrimStart('\')
    if ($keepExtensions -contains $_.Extension.ToLowerInvariant()) {
        $target = Join-Path $DestinationProject $relative
        New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force | Out-Null
        $alreadyCopied = (Test-Path -LiteralPath $target) -and ((Get-Item -LiteralPath $target).Length -eq $_.Length)
        if (-not $alreadyCopied) {
            Copy-Item -LiteralPath $_.FullName -Destination $target
        }
        $manifest.Add("kept`t$relative`t$($_.Length)")
        $script:copiedCount++
        $script:copiedBytes += $_.Length
    } else {
        $manifest.Add("catalogued-only`t$relative`t$($_.Length)")
        $script:skippedCount++
        $script:skippedBytes += $_.Length
    }
}

$manifestPath = Join-Path $DestinationProject 'asset-manifest.tsv'
[System.IO.File]::WriteAllLines($manifestPath, $manifest, [System.Text.UTF8Encoding]::new($false))

[pscustomobject]@{
    Destination = $DestinationProject
    KeptFiles = $copiedCount
    KeptGiB = [math]::Round($copiedBytes / 1GB, 2)
    CataloguedOnlyFiles = $skippedCount
    OmittedGiB = [math]::Round($skippedBytes / 1GB, 2)
    Manifest = $manifestPath
} | Format-List
