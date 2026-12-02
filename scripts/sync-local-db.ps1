<#
.SYNOPSIS
    Builds CMS.Database.sqlproj in Release and publishes the .dacpac to SQL Server / LocalDB.
.DESCRIPTION
    Windows PowerShell 5.1 compatible script that:
    - Starts SQL Server LocalDB when a (localdb)\* server is targeted
    - Locates Visual Studio MSBuild.exe via vswhere.exe
    - Builds CMS.Database\CMS.Database.sqlproj in Release configuration
    - Publishes the compiled .dacpac via sqlpackage.exe with DropObjectsNotInSource=True
      and ExcludeObjectTypes="Users;Logins;RoleMembership"
    - Optionally provisions idempotent local dev logins and database users for
      cms_app and cms_log_writer when -ProvisionDevLogins is specified
#>
[CmdletBinding()]
param(
    [string]$Server = "(localdb)\MSSQLLocalDB",
    [string]$Database = "CMS_Dev",
    [switch]$ProvisionDevLogins
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$scriptDir = if (-not [string]::IsNullOrWhiteSpace($PSScriptRoot)) {
    $PSScriptRoot
}
else {
    Split-Path -Parent $MyInvocation.MyCommand.Path
}
$repoRoot = Split-Path -Parent $scriptDir
$sqlprojPath = Join-Path $repoRoot "CMS.Database\CMS.Database.sqlproj"
$templateProfilePath = Join-Path $repoRoot "CMS.Database\Publish\LocalDev.template.publish.xml"

if (-not (Test-Path -LiteralPath $sqlprojPath -PathType Leaf)) {
    throw "SSDT project not found at '$sqlprojPath'."
}

function Find-VsWhere {
    $cmd = Get-Command vswhere.exe -ErrorAction SilentlyContinue
    if ($null -ne $cmd) {
        return $cmd.Source
    }

    $candidates = @(
        (Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio\Installer\vswhere.exe"),
        (Join-Path $env:ProgramFiles "Microsoft Visual Studio\Installer\vswhere.exe")
    )
    foreach ($candidate in $candidates) {
        if (-not [string]::IsNullOrWhiteSpace($candidate) -and (Test-Path -LiteralPath $candidate -PathType Leaf)) {
            return $candidate
        }
    }
    return $null
}

function Find-VsInstallPath {
    param([string]$VsWherePath)
    if ([string]::IsNullOrWhiteSpace($VsWherePath)) {
        return $null
    }

    $path = & $VsWherePath -latest -products * -requires Microsoft.Component.MSBuild -property installationPath 2>$null | Select-Object -First 1
    if ([string]::IsNullOrWhiteSpace($path)) {
        $path = & $VsWherePath -latest -prerelease -products * -requires Microsoft.Component.MSBuild -property installationPath 2>$null | Select-Object -First 1
    }
    return $path
}

function Find-MSBuild {
    param([string]$VsWherePath)

    if (-not [string]::IsNullOrWhiteSpace($VsWherePath)) {
        $found = & $VsWherePath -latest -products * -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" 2>$null
        if (-not $found) {
            $found = & $VsWherePath -latest -prerelease -products * -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" 2>$null
        }
        foreach ($item in $found) {
            if (-not [string]::IsNullOrWhiteSpace($item) -and (Test-Path -LiteralPath $item -PathType Leaf)) {
                return $item
            }
        }
    }

    $onPath = Get-Command msbuild.exe -ErrorAction SilentlyContinue
    if ($null -ne $onPath) {
        return $onPath.Source
    }

    throw "Could not locate MSBuild.exe via vswhere.exe or PATH. Install Visual Studio 2022/2026 with SSDT."
}

function Find-SqlPackage {
    param([string]$VsInstallPath)

    foreach ($cmdName in @('sqlpackage.exe', 'sqlpackage')) {
        $cmd = Get-Command $cmdName -ErrorAction SilentlyContinue
        if ($null -ne $cmd) {
            return $cmd.Source
        }
    }

    $dotnetToolPath = Join-Path $env:USERPROFILE ".dotnet\tools\sqlpackage.exe"
    if (Test-Path -LiteralPath $dotnetToolPath -PathType Leaf) {
        return $dotnetToolPath
    }

    if (-not [string]::IsNullOrWhiteSpace($VsInstallPath)) {
        $vsDacPath = Join-Path $VsInstallPath "Common7\IDE\Extensions\Microsoft\SQLDB\DAC\SqlPackage.exe"
        if (Test-Path -LiteralPath $vsDacPath -PathType Leaf) {
            return $vsDacPath
        }
    }

    $programFilesSql = Join-Path $env:ProgramFiles "Microsoft SQL Server"
    if (Test-Path -LiteralPath $programFilesSql -PathType Container) {
        $dacMatches = Get-ChildItem -Path $programFilesSql -Filter "SqlPackage.exe" -Recurse -ErrorAction SilentlyContinue |
            Sort-Object FullName -Descending |
            Select-Object -First 1
        if ($null -ne $dacMatches) {
            return $dacMatches.FullName
        }
    }

    throw "Could not locate sqlpackage.exe. Install with: dotnet tool install -g microsoft.sqlpackage"
}

function Invoke-SqlNonQuery {
    param(
        [string]$TargetServer,
        [string]$InitialCatalog,
        [string]$CommandText,
        [hashtable]$Parameters = @{}
    )

    $builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder
    $builder["Data Source"] = $TargetServer
    $builder["Initial Catalog"] = $InitialCatalog
    $builder["Integrated Security"] = $true
    $builder["TrustServerCertificate"] = $true
    $builder["Connect Timeout"] = 30

    $conn = New-Object System.Data.SqlClient.SqlConnection($builder.ConnectionString)
    try {
        $conn.Open()
        $cmd = $conn.CreateCommand()
        $cmd.CommandType = [System.Data.CommandType]::Text
        $cmd.CommandText = $CommandText
        $cmd.CommandTimeout = 60

        foreach ($key in $Parameters.Keys) {
            [void]$cmd.Parameters.AddWithValue($key, $Parameters[$key])
        }

        [void]$cmd.ExecuteNonQuery()
    }
    finally {
        $conn.Dispose()
    }
}

Write-Host ""
Write-Host "CMS Local Database Sync"
Write-Host "Server   : $Server"
Write-Host "Database : $Database"
Write-Host ("-" * 60)

# 1. Start LocalDB if targeted
if ($Server -match '^\(localdb\)\\(.+)$') {
    $instanceName = $Matches[1]
    $sqlLocalDbCmd = Get-Command sqllocaldb.exe -ErrorAction SilentlyContinue
    if ($null -eq $sqlLocalDbCmd) {
        $sqlLocalDbCmd = Get-Command sqllocaldb -ErrorAction SilentlyContinue
    }
    if ($null -eq $sqlLocalDbCmd) {
        throw "LocalDB targeted ('$Server'), but sqllocaldb.exe was not found on PATH."
    }

    Write-Host "Starting LocalDB instance '$instanceName'..."
    & $sqlLocalDbCmd.Source start $instanceName
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Instance start failed; attempting to create and start '$instanceName'..."
        & $sqlLocalDbCmd.Source create $instanceName -s
        if ($LASTEXITCODE -ne 0) {
            throw "Failed to create/start LocalDB instance '$instanceName' (exit code $LASTEXITCODE)."
        }
    }
}

# 2. Locate MSBuild via vswhere and build CMS.Database.sqlproj in Release
$vsWhere = Find-VsWhere
$vsInstallPath = Find-VsInstallPath -VsWherePath $vsWhere
$msbuildPath = Find-MSBuild -VsWherePath $vsWhere

Write-Host "Using MSBuild : $msbuildPath"
& $msbuildPath $sqlprojPath /p:Configuration=Release /nologo /v:minimal
if ($LASTEXITCODE -ne 0) {
    throw "MSBuild failed for '$sqlprojPath' with exit code $LASTEXITCODE."
}

$dacpacPath = Join-Path $repoRoot "CMS.Database\bin\Release\CMS.Database.dacpac"
if (-not (Test-Path -LiteralPath $dacpacPath -PathType Leaf)) {
    $releaseDir = Join-Path $repoRoot "CMS.Database\bin\Release"
    if (Test-Path -LiteralPath $releaseDir -PathType Container) {
        $foundDacpac = Get-ChildItem -Path $releaseDir -Filter "*.dacpac" -Recurse | Select-Object -First 1
        if ($null -ne $foundDacpac) {
            $dacpacPath = $foundDacpac.FullName
        }
    }
}

if (-not (Test-Path -LiteralPath $dacpacPath -PathType Leaf)) {
    throw "Compiled .dacpac not found under CMS.Database\bin\Release."
}

# 3. Publish .dacpac via sqlpackage
$sqlPackagePath = Find-SqlPackage -VsInstallPath $vsInstallPath
Write-Host "Using SqlPackage: $sqlPackagePath"
Write-Host "Publishing .dacpac: $dacpacPath"

$useTemplateProfile =
    ($Server.Equals("(localdb)\MSSQLLocalDB", [System.StringComparison]::OrdinalIgnoreCase)) -and
    ($Database.Equals("CMS_Dev", [System.StringComparison]::OrdinalIgnoreCase)) -and
    (Test-Path -LiteralPath $templateProfilePath -PathType Leaf)

if ($useTemplateProfile) {
    Write-Host "Using profile    : $templateProfilePath"
    $publishArgs = @(
        "/Action:Publish",
        "/SourceFile:$dacpacPath",
        "/Profile:$templateProfilePath",
        "/p:DropObjectsNotInSource=True",
        "/p:ExcludeObjectTypes=Users;Logins;RoleMembership"
    )
}
else {
    $publishArgs = @(
        "/Action:Publish",
        "/SourceFile:$dacpacPath",
        "/TargetServerName:$Server",
        "/TargetDatabaseName:$Database",
        "/TargetTrustServerCertificate:True",
        "/p:DropObjectsNotInSource=True",
        "/p:ExcludeObjectTypes=Users;Logins;RoleMembership"
    )
}

& $sqlPackagePath @publishArgs
if ($LASTEXITCODE -ne 0) {
    throw "SqlPackage publish failed with exit code $LASTEXITCODE."
}

# 4. Provision local dev logins and database users cleanly (idempotent)
if ($ProvisionDevLogins) {
    Write-Host "Provisioning local dev logins and database users (cms_app, cms_log_writer)..."

    $appPassword = if ([string]::IsNullOrWhiteSpace($env:CMS_DEV_APP_PASSWORD)) {
        "CmsApp_LocalDev!2026"
    }
    else {
        $env:CMS_DEV_APP_PASSWORD
    }

    $logPassword = if ([string]::IsNullOrWhiteSpace($env:CMS_DEV_LOG_PASSWORD)) {
        "CmsLog_LocalDev!2026"
    }
    else {
        $env:CMS_DEV_LOG_PASSWORD
    }

    $devAccounts = @(
        @{ Login = "cms_app"; Role = "cms_app"; Password = $appPassword },
        @{ Login = "cms_log_writer"; Role = "cms_log_writer"; Password = $logPassword }
    )

    $ensureLoginSql = @"
IF SUSER_ID(@loginName) IS NULL
BEGIN
    DECLARE @sql nvarchar(max) =
        N'CREATE LOGIN ' + QUOTENAME(@loginName) +
        N' WITH PASSWORD = ' + QUOTENAME(@password, N'''') +
        N', DEFAULT_DATABASE = ' + QUOTENAME(@defaultDb) +
        N', CHECK_POLICY = OFF, CHECK_EXPIRATION = OFF;';
    EXEC (@sql);
END;
"@

    $ensureDbUserSql = @"
DECLARE @sid varbinary(85) = SUSER_SID(@loginName);
IF @sid IS NULL
BEGIN
    RAISERROR(N'Server login %s was not found.', 16, 1, @loginName);
    RETURN;
END;

DECLARE @existingUser sysname = (
    SELECT TOP (1) name
    FROM sys.database_principals
    WHERE sid = @sid AND type IN ('S', 'U', 'G')
);

IF @existingUser IS NULL
BEGIN
    -- Map login to <login>_dev if a database role already holds the same principal name.
    DECLARE @targetUserName sysname = CASE
        WHEN EXISTS (SELECT 1 FROM sys.database_principals WHERE name = @loginName)
            THEN @loginName + N'_dev'
        ELSE @loginName
    END;

    DECLARE @createUserSql nvarchar(max) =
        N'CREATE USER ' + QUOTENAME(@targetUserName) +
        N' FOR LOGIN ' + QUOTENAME(@loginName) + N';';
    EXEC (@createUserSql);
    SET @existingUser = @targetUserName;
END;

IF EXISTS (SELECT 1 FROM sys.database_principals WHERE name = @roleName AND type = 'R')
BEGIN
    IF ISNULL(IS_ROLEMEMBER(@roleName, @existingUser), 0) <> 1
    BEGIN
        DECLARE @addRoleSql nvarchar(max) =
            N'ALTER ROLE ' + QUOTENAME(@roleName) +
            N' ADD MEMBER ' + QUOTENAME(@existingUser) + N';';
        EXEC (@addRoleSql);
    END;
END;
"@

    foreach ($acct in $devAccounts) {
        Invoke-SqlNonQuery -TargetServer $Server -InitialCatalog "master" -CommandText $ensureLoginSql -Parameters @{
            "@loginName" = $acct.Login
            "@password"  = $acct.Password
            "@defaultDb" = $Database
        }

        Invoke-SqlNonQuery -TargetServer $Server -InitialCatalog $Database -CommandText $ensureDbUserSql -Parameters @{
            "@loginName" = $acct.Login
            "@roleName"  = $acct.Role
        }

        Write-Host "  - Verified login and database mapping: $($acct.Login) -> role $($acct.Role)"
    }
}

Write-Host ("-" * 60)
Write-Host "Database sync complete: $Server / $Database"
exit 0
