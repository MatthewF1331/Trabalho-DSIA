# Atalho para o ambiente local preparado nesta máquina. Em outra máquina, siga o README.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$sdkLocal = Join-Path $env:LOCALAPPDATA 'DSIA\dotnet'
if (Test-Path (Join-Path $sdkLocal 'dotnet.exe')) {
    $env:DOTNET_ROOT = $sdkLocal
    $env:PATH = "$sdkLocal;$env:PATH"
}
$pgBin = Join-Path $env:LOCALAPPDATA 'DSIA\postgres\pgsql\bin'
$pgData = Join-Path $env:LOCALAPPDATA 'DSIA\pgdata'
if ((Test-Path "$pgBin\pg_ctl.exe") -and (Test-Path $pgData)) {
    & "$pgBin\pg_ctl.exe" -D $pgData status
    if ($LASTEXITCODE -ne 0) {
        & "$pgBin\pg_ctl.exe" -D $pgData -l "$env:LOCALAPPDATA\DSIA\postgres.log" -o '-p 5432 -h 127.0.0.1' -w start
        if ($LASTEXITCODE -ne 0) { throw 'Não foi possível iniciar o PostgreSQL local.' }
    }
}
dotnet tool restore
if ($LASTEXITCODE -ne 0) { throw 'Falha ao restaurar a ferramenta EF.' }
dotnet ef database update --project src/Estoque.Infrastructure --startup-project src/Estoque.Web
if ($LASTEXITCODE -ne 0) { throw 'Falha ao aplicar as migrations. Confira a conexão com o PostgreSQL.' }
dotnet run --project src/Estoque.Web
