#Requires -Version 7.4
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$PackageVersion,
    [string]$PackageDirectory = (Join-Path $PSScriptRoot '../artifacts/packages')
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$commit = git -C $PSScriptRoot rev-parse HEAD
$base = Join-Path $PackageDirectory "Clc.Prtg.$PackageVersion"
$lib = 'lib/netstandard2.0/prtg-helper'

function Read-PackageText($archive, $name) {
    $reader = [IO.StreamReader]::new($archive.GetEntry($name).Open())
    try { $reader.ReadToEnd() } finally { $reader.Dispose() }
}

# Use only the two archives under test. No project references, shared cache or external package sources.
$work = [IO.Directory]::CreateTempSubdirectory('clc-prtg-').FullName
try {
    $feed = New-Item -ItemType Directory -Path (Join-Path $work 'feed')
    $cache = Join-Path $work 'packages'
    $pdb = Join-Path $work 'prtg-helper.pdb'
    Copy-Item -LiteralPath "$base.nupkg" -Destination $feed.FullName
    foreach ($ext in 'nupkg','snupkg') {
        $archive = [IO.Compression.ZipFile]::OpenRead("$base.$ext")
        try {
            [xml]$spec = Read-PackageText $archive 'Clc.Prtg.nuspec'
            $meta = $spec.package.metadata
            if ($meta.id -cne 'Clc.Prtg' -or $meta.version -cne $PackageVersion -or
                $meta.repository.url -cne 'https://github.com/clcdpc/prtg-helper' -or
                $meta.repository.commit -cne $commit -or $spec.GetElementsByTagName('dependency').Count) {
                throw "Unexpected package metadata in $ext."
            }
            $assets = @($archive.Entries.FullName | Where-Object { $_ -like 'lib/*' })
            if ($ext -eq 'nupkg') {
                if ($meta.authors -ne 'Central Library Consortium' -or $meta.license.InnerText -cne 'MIT' -or
                    $meta.readme -cne 'readme.md' -or $assets.Count -ne 2 -or
                    $assets -cnotcontains "$lib.dll" -or $assets -cnotcontains "$lib.xml") {
                    throw 'Unexpected package metadata or library contents.'
                }
                foreach ($name in 'LICENSE','readme.md') {
                    $source = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot "../$name")
                    if ((Read-PackageText $archive $name) -cne $source) { throw "Incorrect $name in package." }
                }
                [xml]$docs = Read-PackageText $archive "$lib.xml"
                if ($docs.doc.members.member.name -cnotcontains 'M:Clc.Prtg.SensorResult.ToXml') {
                    throw 'Missing IntelliSense documentation.'
                }
            } else {
                if ($assets.Count -ne 1 -or $assets[0] -cne "$lib.pdb") { throw 'Unexpected symbol contents.' }
                [IO.Compression.ZipFileExtensions]::ExtractToFile($archive.GetEntry("$lib.pdb"), $pdb)
            }
        } finally { $archive.Dispose() }
    }

    $consumer = Join-Path $work 'consumer'
    [void][IO.Directory]::CreateDirectory($consumer)
    foreach ($file in 'Consumer.csproj','Program.cs') {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot "PackageConsumer/$file") -Destination $consumer
    }
    $project = Join-Path $consumer 'Consumer.csproj'
    $config = Join-Path $work 'NuGet.Config'
    '<configuration><packageSources><clear /></packageSources></configuration>' | Set-Content -LiteralPath $config
    dotnet restore $project --configfile $config --source $feed.FullName --packages $cache "-p:SmokeVersion=$PackageVersion"
    dotnet build $project -c Release --no-restore "-p:SmokeVersion=$PackageVersion"
    & (Join-Path $consumer 'bin/Release/net48/Consumer.exe') $PackageVersion $commit
    # Hash the raw Git blobs served by Source Link. PowerShell 7.4 preserves native bytes with >.
    $root = Split-Path $PSScriptRoot -Parent
    $blob = Join-Path $work 'source.bin'
    $manifest = Join-Path $work 'sources.json'
    $hashes = [Collections.Generic.Dictionary[string,string]]::new([StringComparer]::Ordinal)
    foreach ($file in (git -C $root -c core.quotePath=false ls-tree -r --name-only $commit -- src/prtg-helper)) {
        if ($file -cnotlike '*.cs') { continue }
        git -C $root cat-file blob "${commit}:$file" > $blob
        $hashes.Add($file, (Get-FileHash -LiteralPath $blob -Algorithm SHA256).Hash)
    }
    ConvertTo-Json -InputObject $hashes | Set-Content -LiteralPath $manifest
    dotnet (Join-Path $consumer 'bin/Release/net10.0/Consumer.dll') $PackageVersion $commit $pdb $manifest
} finally {
    $temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([IO.Path]::DirectorySeparatorChar)
    $resolved = (Resolve-Path -LiteralPath $work).Path
    if ((Split-Path $resolved -Parent) -ne $temp -or (Split-Path $resolved -Leaf) -notlike 'clc-prtg-*' -or
        (Get-Item -LiteralPath $resolved).LinkType) { throw 'Unexpected temporary directory.' }
    Remove-Item -LiteralPath $resolved -Recurse -Force
}
