<#
.SYNOPSIS
    Validates College Management System (CMS) engineering guardrails.
.DESCRIPTION
    Windows PowerShell 5.1 compatible static check covering:
    - Blocked .slnx solution files
    - Tracked or unignored secret files
    - Disallowed UTF-16 surrogate emojis and BMP dingbats/symbols
    - Banned XML doc comments (/// <summary>) in .cs files
    - Mandatory Author / Date / Purpose file headers in CMS.* .cs and .sql files
    - Forbidden packages/frameworks (EntityFramework, Dapper, NHibernate, Hangfire, EPPlus, tailwindcss)
    - SqlConnection / SqlClient isolation outside CMS.DataAccess (and CMS.Tests)
    - CMS.Models zero-NuGet / netstandard2.0 purity checks
    - CMS.Web.csproj Area_<Module>_* registration checks
    - CMS.Database.sqlproj Schema_* and PostDeployment_Seeds (<None>) registration checks
#>
[CmdletBinding()]
param(
    [string]$RepoRoot = ""
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($RepoRoot)) {
    $scriptDir = if (-not [string]::IsNullOrWhiteSpace($PSScriptRoot)) {
        $PSScriptRoot
    }
    else {
        Split-Path -Parent $MyInvocation.MyCommand.Path
    }
    $RepoRoot = Split-Path -Parent $scriptDir
}

$resolvedRoot = [System.IO.Path]::GetFullPath($RepoRoot).TrimEnd('\', '/')
if (-not (Test-Path -LiteralPath $resolvedRoot -PathType Container)) {
    Write-Error "Repository root not found: $resolvedRoot"
    exit 1
}

$excludedDirNames = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
foreach ($d in @('.git', 'bin', 'obj', 'packages', '.vs', 'TestResults')) {
    [void]$excludedDirNames.Add($d)
}

function Get-RelativeUnixPath {
    param(
        [string]$BasePath,
        [string]$TargetPath
    )
    $fullTarget = [System.IO.Path]::GetFullPath($TargetPath)
    if ($fullTarget.StartsWith($BasePath, [System.StringComparison]::OrdinalIgnoreCase)) {
        $rel = $fullTarget.Substring($BasePath.Length).TrimStart('\', '/')
        return $rel.Replace('\', '/')
    }
    return $fullTarget.Replace('\', '/')
}

function Get-RepoFiles {
    param([string]$RootPath)

    $results = New-Object System.Collections.Generic.List[System.IO.FileInfo]
    $stack = New-Object System.Collections.Generic.Stack[string]
    $stack.Push($RootPath)

    while ($stack.Count -gt 0) {
        $currentDir = $stack.Pop()
        try {
            foreach ($filePath in [System.IO.Directory]::GetFiles($currentDir)) {
                $results.Add([System.IO.FileInfo]::new($filePath))
            }
            foreach ($subDir in [System.IO.Directory]::GetDirectories($currentDir)) {
                $dirName = [System.IO.Path]::GetFileName($subDir)
                if (-not $excludedDirNames.Contains($dirName)) {
                    $stack.Push($subDir)
                }
            }
        }
        catch {
            throw "Failed enumerating directory '$currentDir': $($_.Exception.Message)"
        }
    }

    return $results
}

function Get-LineNumberAtOffset {
    param(
        [string]$Text,
        [int]$Offset
    )
    if ($Offset -le 0) {
        return 1
    }
    $prefix = $Text.Substring(0, [Math]::Min($Offset, $Text.Length))
    return ([regex]::Matches($prefix, "`n").Count + 1)
}

function Remove-XmlComments {
    param([string]$Text)
    return [regex]::Replace($Text, '<!--[\s\S]*?-->', '')
}

function Remove-RazorAndHtmlComments {
    param([string]$Text)
    $noRazor = [regex]::Replace($Text, '@\*[\s\S]*?\*@', '')
    return [regex]::Replace($noRazor, '<!--[\s\S]*?-->', '')
}

function Remove-CSharpComments {
    param([string]$Text)
    # Tokenize string/char literals vs comments so trailing comments ("// no Dapper") are removed
    # without corrupting URLs or escapes inside string literals.
    $pattern = '"""[\s\S]*?"""|@"[^"]*(?:""[^"]*)*"|"(?:\\.|[^"\\])*"|''(?:\\.|[^''\\])*''|//[^\r\n]*|/\*[\s\S]*?\*/'
    return [regex]::Replace($Text, $pattern, {
        param($match)
        if ($match.Value.StartsWith('//') -or $match.Value.StartsWith('/*')) {
            return ' '
        }
        return $match.Value
    })
}

$checkResults = New-Object System.Collections.Generic.List[PSObject]

function Record-Check {
    param(
        [string]$Name,
        [System.Collections.Generic.List[string]]$Violations
    )
    $checkResults.Add([PSCustomObject]@{
        Name       = $Name
        Passed     = ($Violations.Count -eq 0)
        Violations = $Violations
    })
}

$allFiles = Get-RepoFiles -RootPath $resolvedRoot

# 1. Block .slnx files anywhere in repository
$slnxViolations = New-Object System.Collections.Generic.List[string]
foreach ($file in $allFiles) {
    if ($file.Extension.Equals('.slnx', [System.StringComparison]::OrdinalIgnoreCase)) {
        $rel = Get-RelativeUnixPath -BasePath $resolvedRoot -TargetPath $file.FullName
        $slnxViolations.Add("$rel : .slnx files are forbidden; use classic CollegeManagementSystem.sln")
    }
}
Record-Check -Name "Solution format (.slnx ban)" -Violations $slnxViolations

# 2. Block committed or non-gitignored secret files
$secretViolations = New-Object System.Collections.Generic.List[string]
$secretCandidatePaths = New-Object System.Collections.Generic.HashSet[string]([System.StringComparer]::OrdinalIgnoreCase)

$gitDir = Join-Path $resolvedRoot '.git'
$gitCmd = Get-Command git.exe -ErrorAction SilentlyContinue
if ($null -eq $gitCmd) {
    $gitCmd = Get-Command git -ErrorAction SilentlyContinue
}

if ((Test-Path -LiteralPath $gitDir) -and ($null -ne $gitCmd)) {
    $tracked = & $gitCmd.Source -C $resolvedRoot -c core.quotepath=false ls-files
    if ($LASTEXITCODE -ne 0) {
        $secretViolations.Add("git ls-files failed with exit code $LASTEXITCODE")
    }
    else {
        foreach ($line in $tracked) {
            if (-not [string]::IsNullOrWhiteSpace($line)) {
                [void]$secretCandidatePaths.Add($line.Replace('\', '/'))
            }
        }
    }

    $untracked = & $gitCmd.Source -C $resolvedRoot -c core.quotepath=false ls-files --others --exclude-standard
    if ($LASTEXITCODE -ne 0) {
        $secretViolations.Add("git ls-files --others failed with exit code $LASTEXITCODE")
    }
    else {
        foreach ($line in $untracked) {
            if (-not [string]::IsNullOrWhiteSpace($line)) {
                [void]$secretCandidatePaths.Add($line.Replace('\', '/'))
            }
        }
    }
}
else {
    foreach ($file in $allFiles) {
        [void]$secretCandidatePaths.Add((Get-RelativeUnixPath -BasePath $resolvedRoot -TargetPath $file.FullName))
    }
}

foreach ($relPath in $secretCandidatePaths) {
    $fileName = [System.IO.Path]::GetFileName($relPath)
    if ($fileName.EndsWith('.example', [System.StringComparison]::OrdinalIgnoreCase)) {
        continue
    }

    $isForbiddenSecret =
        ($fileName -match '\.Secrets\.config$') -or
        ($fileName -match '^appsettings\.Local\.json$') -or
        ($fileName -match '\.pfx$') -or
        ($fileName -match '^\.env(?:\..+)?$') -or
        (($fileName -match '\.[Pp]ublish\.xml$') -and (-not ($fileName -match '\.template\.publish\.xml$')))

    if ($isForbiddenSecret) {
        $secretViolations.Add("$relPath : Secret, certificate, env, or non-template publish file must not be tracked or unignored")
    }
}
Record-Check -Name "Secret files check (tracked or unignored)" -Violations $secretViolations

# 3. Emoji and disallowed symbol scan
$emojiViolations = New-Object System.Collections.Generic.List[string]
$emojiExtensions = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
foreach ($ext in @('.cs', '.cshtml', '.sql', '.css', '.js', '.ps1', '.yml', '.yaml', '.md')) {
    [void]$emojiExtensions.Add($ext)
}

$emojiScannedCount = 0
$surrogateRegex = [regex]::new('[\uD800-\uDBFF][\uDC00-\uDFFF]')
$bmpSymbolRegex = [regex]::new('[\u2600-\u27BF]')

foreach ($file in $allFiles) {
    if (-not $emojiExtensions.Contains($file.Extension)) {
        continue
    }

    $emojiScannedCount++
    $rel = Get-RelativeUnixPath -BasePath $resolvedRoot -TargetPath $file.FullName
    $text = [System.IO.File]::ReadAllText($file.FullName)

    foreach ($m in $surrogateRegex.Matches($text)) {
        $lineNum = Get-LineNumberAtOffset -Text $text -Offset $m.Index
        $cp = [char]::ConvertToUtf32($m.Value, 0).ToString('X4')
        $emojiViolations.Add("$rel (Line $lineNum): Disallowed surrogate-pair emoji U+$cp")
    }

    foreach ($m in $bmpSymbolRegex.Matches($text)) {
        $lineNum = Get-LineNumberAtOffset -Text $text -Offset $m.Index
        $cp = ([int][char]$m.Value[0]).ToString('X4')
        $emojiViolations.Add("$rel (Line $lineNum): Disallowed BMP symbol/dingbat U+$cp")
    }
}
Record-Check -Name "Emoji and disallowed symbol scan ($emojiScannedCount files)" -Violations $emojiViolations

# 4. Block /// <summary> XML doc comments in .cs files
$xmlDocViolations = New-Object System.Collections.Generic.List[string]
$summaryRegex = [regex]::new('(?m)^\s*///\s*<summary\b')

foreach ($file in $allFiles) {
    if (-not $file.Extension.Equals('.cs', [System.StringComparison]::OrdinalIgnoreCase)) {
        continue
    }

    $rel = Get-RelativeUnixPath -BasePath $resolvedRoot -TargetPath $file.FullName
    $text = [System.IO.File]::ReadAllText($file.FullName)
    foreach ($m in $summaryRegex.Matches($text)) {
        $lineNum = Get-LineNumberAtOffset -Text $text -Offset $m.Index
        $xmlDocViolations.Add("$rel (Line $lineNum): XML doc tag '/// <summary>' is forbidden; use concise // comments")
    }
}
Record-Check -Name "XML doc comment ban (/// <summary>)" -Violations $xmlDocViolations

# 5. Mandatory Author / Date / Purpose header comments in CMS.* .cs and .sql files
$headerViolations = New-Object System.Collections.Generic.List[string]
foreach ($file in $allFiles) {
    $rel = Get-RelativeUnixPath -BasePath $resolvedRoot -TargetPath $file.FullName
    if (-not ($rel -match '^CMS\.[^/]+/')) {
        continue
    }

    $ext = $file.Extension.ToLowerInvariant()
    if ($ext -ne '.cs' -and $ext -ne '.sql') {
        continue
    }

    if ($file.Name.Equals('AssemblyInfo.cs', [System.StringComparison]::OrdinalIgnoreCase)) {
        continue
    }

    $text = [System.IO.File]::ReadAllText($file.FullName)
    if ($text.Length -gt 0 -and $text[0] -eq [char]0xFEFF) {
        $text = $text.Substring(1)
    }

    $lines = $text -split "\r?\n"
    $maxLines = [Math]::Min(25, $lines.Length)
    $headerWindow = ($lines[0..($maxLines - 1)] -join "`n")

    if ($ext -eq '.cs') {
        $commentPrefix = '(?://|/\*|\*)'
    }
    else {
        $commentPrefix = '(?:--|/\*|\*)'
    }

    $missing = New-Object System.Collections.Generic.List[string]
    if ($headerWindow -notmatch "(?im)$commentPrefix\s*Author\s*:\s*\S+") {
        $missing.Add('Author')
    }
    if ($headerWindow -notmatch "(?im)$commentPrefix\s*Date\s*:\s*\S+") {
        $missing.Add('Date')
    }
    if ($headerWindow -notmatch "(?im)$commentPrefix\s*Purpose(?:\s*/\s*Description)?\s*:\s*\S+") {
        $missing.Add('Purpose')
    }

    if ($missing.Count -gt 0) {
        $headerViolations.Add("$rel : Missing file header field(s) in top 25 lines: $($missing -join ', ')")
    }
}
Record-Check -Name "File header comments (Author, Date, Purpose)" -Violations $headerViolations

# 6. Block forbidden frameworks/packages in .csproj, packages.config, .cs, .cshtml, package.json
$frameworkViolations = New-Object System.Collections.Generic.List[string]
$forbiddenProjectRegex = [regex]::new('(?i)\b(EntityFramework\w*|Dapper|NHibernate|Hangfire|EPPlus|tailwindcss)\b')
$forbiddenCodeRegex = [regex]::new('(?i)\b(EntityFramework\w*|Microsoft\.EntityFrameworkCore|System\.Data\.Entity|Dapper|NHibernate|Hangfire|EPPlus|OfficeOpenXml|tailwindcss)\b|cdn\.tailwindcss\.com')

foreach ($file in $allFiles) {
    $rel = Get-RelativeUnixPath -BasePath $resolvedRoot -TargetPath $file.FullName
    $ext = $file.Extension.ToLowerInvariant()
    $isPackagesConfig = $file.Name.Equals('packages.config', [System.StringComparison]::OrdinalIgnoreCase)
    $isPackageJson = $file.Name.Equals('package.json', [System.StringComparison]::OrdinalIgnoreCase)

    if ($ext -eq '.csproj' -or $isPackagesConfig) {
        $raw = [System.IO.File]::ReadAllText($file.FullName)
        $clean = Remove-XmlComments -Text $raw
        foreach ($m in $forbiddenProjectRegex.Matches($clean)) {
            $frameworkViolations.Add("$rel : Forbidden framework/package '$($m.Value)'")
        }
    }
    elseif ($isPackageJson) {
        $raw = [System.IO.File]::ReadAllText($file.FullName)
        if ($raw -match '(?i)\btailwindcss\b') {
            $frameworkViolations.Add("$rel : Forbidden package 'tailwindcss'")
        }
    }
    elseif ($ext -eq '.cs') {
        $raw = [System.IO.File]::ReadAllText($file.FullName)
        $clean = Remove-CSharpComments -Text $raw
        foreach ($m in $forbiddenCodeRegex.Matches($clean)) {
            $frameworkViolations.Add("$rel : Forbidden framework/package usage '$($m.Value)'")
        }
    }
    elseif ($ext -eq '.cshtml') {
        $raw = [System.IO.File]::ReadAllText($file.FullName)
        $clean = Remove-RazorAndHtmlComments -Text $raw
        foreach ($m in $forbiddenCodeRegex.Matches($clean)) {
            $frameworkViolations.Add("$rel : Forbidden framework/package usage '$($m.Value)'")
        }
    }
}
Record-Check -Name "Forbidden frameworks and packages" -Violations $frameworkViolations

# 7. SqlConnection / SqlClient isolation boundary
$sqlClientViolations = New-Object System.Collections.Generic.List[string]
$anySqlClientRegex = [regex]::new('(?i)\b(SqlConnection|Microsoft\.Data\.SqlClient|System\.Data\.SqlClient)\b')
$legacySqlClientRegex = [regex]::new('(?i)\bSystem\.Data\.SqlClient\b')

foreach ($file in $allFiles) {
    $rel = Get-RelativeUnixPath -BasePath $resolvedRoot -TargetPath $file.FullName
    if (-not ($rel -match '^CMS\.[^/]+/')) {
        continue
    }

    $ext = $file.Extension.ToLowerInvariant()
    $isPackagesConfig = $file.Name.Equals('packages.config', [System.StringComparison]::OrdinalIgnoreCase)
    if ($ext -ne '.cs' -and $ext -ne '.cshtml' -and $ext -ne '.csproj' -and -not $isPackagesConfig) {
        continue
    }

    $raw = [System.IO.File]::ReadAllText($file.FullName)
    if ($ext -eq '.cs') {
        $clean = Remove-CSharpComments -Text $raw
    }
    elseif ($ext -eq '.cshtml') {
        $clean = Remove-RazorAndHtmlComments -Text $raw
    }
    else {
        $clean = Remove-XmlComments -Text $raw
    }

    $inDataAccessOrTests = ($rel -match '^CMS\.(?:DataAccess|Tests)/')
    if ($inDataAccessOrTests) {
        foreach ($m in $legacySqlClientRegex.Matches($clean)) {
            $sqlClientViolations.Add("$rel : Legacy '$($m.Value)' is forbidden; use Microsoft.Data.SqlClient")
        }
    }
    else {
        foreach ($m in $anySqlClientRegex.Matches($clean)) {
            $sqlClientViolations.Add("$rel : '$($m.Value)' is forbidden outside CMS.DataAccess (and CMS.Tests)")
        }
    }
}
Record-Check -Name "SqlClient isolation boundary" -Violations $sqlClientViolations

# 8. CMS.Models pure-POCO check (zero NuGet packages, no DateOnly/TimeOnly/System.Text.Json)
$modelsViolations = New-Object System.Collections.Generic.List[string]
$modelsCsproj = Join-Path $resolvedRoot 'CMS.Models\CMS.Models.csproj'
if (Test-Path -LiteralPath $modelsCsproj) {
    try {
        $modelsXml = [xml](Get-Content -LiteralPath $modelsCsproj -Raw)
        $pkgNodes = $modelsXml.SelectNodes("//*[local-name()='PackageReference']")
        if ($null -ne $pkgNodes -and $pkgNodes.Count -gt 0) {
            foreach ($node in $pkgNodes) {
                $modelsViolations.Add("CMS.Models/CMS.Models.csproj : NuGet PackageReference '$($node.GetAttribute('Include'))' is forbidden in CMS.Models")
            }
        }
    }
    catch {
        $modelsViolations.Add("CMS.Models/CMS.Models.csproj : Invalid XML - $($_.Exception.Message)")
    }
}
foreach ($file in $allFiles) {
    $rel = Get-RelativeUnixPath -BasePath $resolvedRoot -TargetPath $file.FullName
    if (($rel -match '^CMS\.Models/') -and $file.Extension.Equals('.cs', [System.StringComparison]::OrdinalIgnoreCase)) {
        $clean = Remove-CSharpComments -Text ([System.IO.File]::ReadAllText($file.FullName))
        if ($clean -match '\b(DateOnly|TimeOnly)\b') {
            $modelsViolations.Add("$rel : DateOnly/TimeOnly cannot be used in netstandard2.0 CMS.Models")
        }
        if ($clean -match '\bSystem\.Text\.Json\b') {
            $modelsViolations.Add("$rel : System.Text.Json is forbidden in dependency-free CMS.Models")
        }
    }
}
Record-Check -Name "CMS.Models zero-NuGet and netstandard2.0 purity" -Violations $modelsViolations

# 9. Validate CMS.Web/CMS.Web.csproj Area_<Module>_* registration
$webViolations = New-Object System.Collections.Generic.List[string]
$webDir = Join-Path $resolvedRoot 'CMS.Web'
$webCsprojPath = Join-Path $webDir 'CMS.Web.csproj'

if (-not (Test-Path -LiteralPath $webCsprojPath -PathType Leaf)) {
    $webViolations.Add("CMS.Web/CMS.Web.csproj : File not found")
}
else {
    try {
        $webXml = New-Object System.Xml.XmlDocument
        $webXml.Load($webCsprojPath)

        $areaItemGroups = @{}
        $itemGroupNodes = $webXml.SelectNodes("//*[local-name()='ItemGroup']")
        foreach ($ig in $itemGroupNodes) {
            $label = $ig.GetAttribute('Label')
            if ($label -match '^Area_([A-Za-z0-9]+)_(Compile|Content)$') {
                $modName = $Matches[1]
                $kind = $Matches[2]
                if (-not $areaItemGroups.ContainsKey($modName)) {
                    $areaItemGroups[$modName] = @{
                        Compile = New-Object System.Collections.Generic.HashSet[string]([System.StringComparer]::OrdinalIgnoreCase)
                        Content = New-Object System.Collections.Generic.HashSet[string]([System.StringComparer]::OrdinalIgnoreCase)
                        Labels  = New-Object System.Collections.Generic.HashSet[string]([System.StringComparer]::OrdinalIgnoreCase)
                    }
                }
                [void]$areaItemGroups[$modName].Labels.Add($label)

                foreach ($child in $ig.ChildNodes) {
                    if ($child.NodeType -ne [System.Xml.XmlNodeType]::Element) {
                        continue
                    }
                    $inc = $child.GetAttribute('Include')
                    if ([string]::IsNullOrWhiteSpace($inc)) {
                        continue
                    }
                    $normInc = $inc.Replace('/', '\')
                    if ($child.LocalName -eq 'Compile') {
                        [void]$areaItemGroups[$modName].Compile.Add($normInc)
                    }
                    elseif ($child.LocalName -eq 'Content') {
                        [void]$areaItemGroups[$modName].Content.Add($normInc)
                    }
                }
            }
        }

        $expectedAreas = @(
            'Auth', 'MasterData', 'Admissions', 'Students', 'Faculty', 'Timetable',
            'Attendance', 'Exams', 'Fees', 'Library', 'HostelTransport', 'Communication',
            'Portal', 'Reports'
        )
        foreach ($area in $expectedAreas) {
            if (-not $areaItemGroups.ContainsKey($area)) {
                $webViolations.Add("CMS.Web/CMS.Web.csproj : Missing ItemGroup blocks for Area_${area}_Compile / Area_${area}_Content")
            }
            else {
                if (-not $areaItemGroups[$area].Labels.Contains("Area_${area}_Compile")) {
                    $webViolations.Add("CMS.Web/CMS.Web.csproj : Missing <ItemGroup Label=`"Area_${area}_Compile`">")
                }
                if (-not $areaItemGroups[$area].Labels.Contains("Area_${area}_Content")) {
                    $webViolations.Add("CMS.Web/CMS.Web.csproj : Missing <ItemGroup Label=`"Area_${area}_Content`">")
                }
            }
        }

        # Verify every .cs and .cshtml under CMS.Web/Areas/<Module>/ is in matching Area_<Module>_*
        foreach ($file in $allFiles) {
            $rel = Get-RelativeUnixPath -BasePath $resolvedRoot -TargetPath $file.FullName
            if ($rel -match '^CMS\.Web/Areas/([^/]+)/(.+)$') {
                $mod = $Matches[1]
                $ext = $file.Extension.ToLowerInvariant()
                if ($ext -ne '.cs' -and $ext -ne '.cshtml') {
                    continue
                }

                $webRel = ("Areas/$mod/" + $Matches[2]).Replace('/', '\')
                if (-not $areaItemGroups.ContainsKey($mod)) {
                    $webViolations.Add("$rel : No <ItemGroup Label=`"Area_${mod}_*`"> block found in CMS.Web.csproj")
                    continue
                }

                if ($ext -eq '.cs') {
                    if (-not $areaItemGroups[$mod].Compile.Contains($webRel)) {
                        $webViolations.Add("$rel : Missing <Compile Include=`"$webRel`" /> inside <ItemGroup Label=`"Area_${mod}_Compile`">")
                    }
                }
                else {
                    if (-not $areaItemGroups[$mod].Content.Contains($webRel)) {
                        $webViolations.Add("$rel : Missing <Content Include=`"$webRel`" /> inside <ItemGroup Label=`"Area_${mod}_Content`">")
                    }
                }
            }
        }

        # Verify all Area_<Module>_* entries exist on disk
        foreach ($mod in $areaItemGroups.Keys) {
            foreach ($entry in $areaItemGroups[$mod].Compile) {
                $full = Join-Path $webDir $entry
                if (-not (Test-Path -LiteralPath $full -PathType Leaf)) {
                    $webViolations.Add("CMS.Web/CMS.Web.csproj : Missing disk file for Compile Include=`"$entry`" in Area_${mod}")
                }
            }
            foreach ($entry in $areaItemGroups[$mod].Content) {
                $full = Join-Path $webDir $entry
                if (-not (Test-Path -LiteralPath $full -PathType Leaf)) {
                    $webViolations.Add("CMS.Web/CMS.Web.csproj : Missing disk file for Content Include=`"$entry`" in Area_${mod}")
                }
            }
        }
    }
    catch {
        $webViolations.Add("CMS.Web/CMS.Web.csproj : Failed to parse XML - $($_.Exception.Message)")
    }
}
Record-Check -Name "CMS.Web.csproj Area ItemGroup registration" -Violations $webViolations

# 10. Validate CMS.Database/CMS.Database.sqlproj Schema_* and PostDeployment_Seeds registration
$dbViolations = New-Object System.Collections.Generic.List[string]
$dbDir = Join-Path $resolvedRoot 'CMS.Database'
$dbSqlprojPath = Join-Path $dbDir 'CMS.Database.sqlproj'

if (-not (Test-Path -LiteralPath $dbSqlprojPath -PathType Leaf)) {
    $dbViolations.Add("CMS.Database/CMS.Database.sqlproj : File not found")
}
else {
    try {
        $dbXml = New-Object System.Xml.XmlDocument
        $dbXml.Load($dbSqlprojPath)

        $expectedSchemaLabels = @(
            'Schema_Security', 'Schema_auth', 'Schema_mst', 'Schema_adm', 'Schema_sis',
            'Schema_fac', 'Schema_tt', 'Schema_att', 'Schema_exam', 'Schema_fee',
            'Schema_lib', 'Schema_ht', 'Schema_comm', 'Schema_audit', 'Schema_logging'
        )
        $moduleSchemas = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
        foreach ($s in @('auth', 'mst', 'adm', 'sis', 'fac', 'tt', 'att', 'exam', 'fee', 'lib', 'ht', 'comm', 'audit', 'logging')) {
            [void]$moduleSchemas.Add($s)
        }

        $labeledGroups = @{}
        $postDeployItems = New-Object System.Collections.Generic.HashSet[string]([System.StringComparer]::OrdinalIgnoreCase)
        $preDeployItems = New-Object System.Collections.Generic.HashSet[string]([System.StringComparer]::OrdinalIgnoreCase)
        $allReferencedDbFiles = New-Object System.Collections.Generic.List[string]

        $dbItemGroups = $dbXml.SelectNodes("//*[local-name()='ItemGroup']")
        foreach ($ig in $dbItemGroups) {
            $label = $ig.GetAttribute('Label')
            if (-not [string]::IsNullOrWhiteSpace($label)) {
                if (-not $labeledGroups.ContainsKey($label)) {
                    $labeledGroups[$label] = @{
                        Build      = New-Object System.Collections.Generic.HashSet[string]([System.StringComparer]::OrdinalIgnoreCase)
                        None       = New-Object System.Collections.Generic.HashSet[string]([System.StringComparer]::OrdinalIgnoreCase)
                        PostDeploy = New-Object System.Collections.Generic.HashSet[string]([System.StringComparer]::OrdinalIgnoreCase)
                        PreDeploy  = New-Object System.Collections.Generic.HashSet[string]([System.StringComparer]::OrdinalIgnoreCase)
                    }
                }
            }

            foreach ($child in $ig.ChildNodes) {
                if ($child.NodeType -ne [System.Xml.XmlNodeType]::Element) {
                    continue
                }
                $inc = $child.GetAttribute('Include')
                if ([string]::IsNullOrWhiteSpace($inc)) {
                    continue
                }
                $normInc = $inc.Replace('/', '\')

                if ($child.LocalName -in @('Build', 'None', 'PostDeploy', 'PreDeploy')) {
                    $allReferencedDbFiles.Add($normInc)
                }

                if ($child.LocalName -eq 'Build') {
                    if ($normInc -match '^Scripts\\PostDeployment\\Seeds\\') {
                        $dbViolations.Add("CMS.Database/CMS.Database.sqlproj : Seed script '$normInc' must use <None Include=...>, never <Build Include=...>")
                    }
                    if ($normInc -match '^Scripts\\PostDeployment\\Script\.PostDeployment\.sql$') {
                        $dbViolations.Add("CMS.Database/CMS.Database.sqlproj : '$normInc' must use <PostDeploy Include=...>, never <Build Include=...>")
                    }
                }

                if ($child.LocalName -eq 'PostDeploy') {
                    [void]$postDeployItems.Add($normInc)
                }
                elseif ($child.LocalName -eq 'PreDeploy') {
                    [void]$preDeployItems.Add($normInc)
                }

                if (-not [string]::IsNullOrWhiteSpace($label) -and $labeledGroups.ContainsKey($label)) {
                    if ($child.LocalName -eq 'Build') {
                        [void]$labeledGroups[$label].Build.Add($normInc)
                    }
                    elseif ($child.LocalName -eq 'None') {
                        [void]$labeledGroups[$label].None.Add($normInc)
                    }
                    elseif ($child.LocalName -eq 'PostDeploy') {
                        [void]$labeledGroups[$label].PostDeploy.Add($normInc)
                    }
                    elseif ($child.LocalName -eq 'PreDeploy') {
                        [void]$labeledGroups[$label].PreDeploy.Add($normInc)
                    }
                }
            }
        }

        foreach ($lbl in $expectedSchemaLabels) {
            if (-not $labeledGroups.ContainsKey($lbl)) {
                $dbViolations.Add("CMS.Database/CMS.Database.sqlproj : Missing <ItemGroup Label=`"$lbl`">")
            }
        }
        if (-not $labeledGroups.ContainsKey('PostDeployment_Seeds')) {
            $dbViolations.Add("CMS.Database/CMS.Database.sqlproj : Missing <ItemGroup Label=`"PostDeployment_Seeds`">")
        }

        # Verify every .sql file on disk under CMS.Database is registered in its matching ItemGroup
        foreach ($file in $allFiles) {
            $rel = Get-RelativeUnixPath -BasePath $resolvedRoot -TargetPath $file.FullName
            if (-not ($rel -match '^CMS\.Database/(.+)$')) {
                continue
            }
            if (-not $file.Extension.Equals('.sql', [System.StringComparison]::OrdinalIgnoreCase)) {
                continue
            }

            $dbRel = $Matches[1].Replace('/', '\')

            if ($dbRel -match '^Scripts\\PostDeployment\\Seeds\\') {
                if (-not $labeledGroups.ContainsKey('PostDeployment_Seeds') -or -not $labeledGroups['PostDeployment_Seeds'].None.Contains($dbRel)) {
                    $dbViolations.Add("$rel : Must be registered as <None Include=`"$dbRel`" /> inside <ItemGroup Label=`"PostDeployment_Seeds`">")
                }
            }
            elseif ($dbRel -match '^Scripts\\PostDeployment\\') {
                if (-not $postDeployItems.Contains($dbRel)) {
                    $dbViolations.Add("$rel : Post-deployment script must be registered as <PostDeploy Include=`"$dbRel`" /> in CMS.Database.sqlproj")
                }
            }
            elseif ($dbRel -match '^Scripts\\PreDeployment\\') {
                if (-not $preDeployItems.Contains($dbRel)) {
                    $dbViolations.Add("$rel : Pre-deployment script must be registered as <PreDeploy Include=`"$dbRel`" /> in CMS.Database.sqlproj")
                }
            }
            elseif ($dbRel -match '^(?:Security|Storage)\\') {
                if (-not $labeledGroups.ContainsKey('Schema_Security') -or -not $labeledGroups['Schema_Security'].Build.Contains($dbRel)) {
                    $dbViolations.Add("$rel : Must be registered as <Build Include=`"$dbRel`" /> inside <ItemGroup Label=`"Schema_Security`">")
                }
            }
            elseif ($dbRel -match '^([^\\]+)\\') {
                $topFolder = $Matches[1]
                if ($moduleSchemas.Contains($topFolder)) {
                    $targetLabel = "Schema_$($topFolder.ToLowerInvariant())"
                    if (-not $labeledGroups.ContainsKey($targetLabel) -or -not $labeledGroups[$targetLabel].Build.Contains($dbRel)) {
                        $dbViolations.Add("$rel : Must be registered as <Build Include=`"$dbRel`" /> inside <ItemGroup Label=`"$targetLabel`">")
                    }
                }
                else {
                    $dbViolations.Add("$rel : Unexpected folder '$topFolder' for .sql file; place under a schema folder, Security/, Storage/, or Scripts/PostDeployment/")
                }
            }
            else {
                $dbViolations.Add("$rel : Stray root .sql file inside CMS.Database; place under a schema folder, Security/, Storage/, or Scripts/PostDeployment/")
            }
        }

        # Verify all referenced SQL/template files exist on disk and block non-template publish profiles
        foreach ($refPath in $allReferencedDbFiles) {
            if ($refPath -match '\.[Pp]ublish\.xml$' -and -not ($refPath -match '^Publish\\[^\\]+\.template\.publish\.xml$')) {
                $dbViolations.Add("CMS.Database/CMS.Database.sqlproj : Only Publish\*.template.publish.xml profiles may be referenced (found '$refPath')")
            }
            $full = Join-Path $dbDir $refPath
            if (-not (Test-Path -LiteralPath $full -PathType Leaf)) {
                $dbViolations.Add("CMS.Database/CMS.Database.sqlproj : Referenced file does not exist on disk: $refPath")
            }
        }
    }
    catch {
        $dbViolations.Add("CMS.Database/CMS.Database.sqlproj : Failed to parse XML - $($_.Exception.Message)")
    }
}
Record-Check -Name "CMS.Database.sqlproj Schema and Seed registration" -Violations $dbViolations

# Print clean summary report
Write-Host ""
Write-Host "CMS Guardrail Verification"
Write-Host "Repository: $resolvedRoot"
Write-Host ("-" * 60)

$totalViolations = 0
foreach ($res in $checkResults) {
    if ($res.Passed) {
        Write-Host "[PASS] $($res.Name)"
    }
    else {
        Write-Host "[FAIL] $($res.Name) ($($res.Violations.Count))"
        foreach ($v in $res.Violations) {
            Write-Host "  - $v"
            $totalViolations++
        }
    }
}

Write-Host ("-" * 60)
if ($totalViolations -eq 0) {
    Write-Host "Result: PASS (0 violations)"
    exit 0
}
else {
    Write-Host "Result: FAIL ($totalViolations violation(s))"
    exit 1
}
