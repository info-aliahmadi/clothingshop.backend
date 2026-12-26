param([string]$Bin = 'C:\Program Files\PostgreSQL\18\bin', [switch]$NoBuild)
$previousBin = $env:HYDRA_TEST_PG_BIN
try {
    $env:HYDRA_TEST_PG_BIN = (Resolve-Path -LiteralPath $Bin -ErrorAction Stop).Path
    $options = @()
    if ($NoBuild) { $options += '--no-build' }
    dotnet test "$PSScriptRoot\..\Hydra.slnx" @options
    if ($LASTEXITCODE) { throw 'Tests failed' }
} finally {
    $env:HYDRA_TEST_PG_BIN = $previousBin
}
