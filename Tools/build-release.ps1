# Gera o .aab assinado para a Play Store (Builds/TiraTinta.aab).
# Uso (Unity fechada, na raiz do projeto):  & .\Tools\build-release.ps1 [-VersionCode 2]
# A senha da keystore é pedida aqui e só existe enquanto o script roda; nada é salvo em disco.
param([int]$VersionCode = 1)

$unity = 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe'
$project = Split-Path -Parent $PSScriptRoot
$keystore = Join-Path $project 'user.keystore'

if (-not (Test-Path $keystore)) { Write-Host "Keystore nao encontrada em $keystore. Restaure a copia de seguranca: sem ela nao da para atualizar o jogo na loja." -ForegroundColor Red; exit 1 }

$aberto = Get-Process Unity -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowTitle -like '*Endless-Runner*' }
if ($aberto) { Write-Host "Feche o Unity antes (o projeto esta aberto nele) e rode de novo." -ForegroundColor Red; exit 1 }

$secure = Read-Host -AsSecureString 'Senha da keystore'
$secureKey = Read-Host -AsSecureString 'Senha da chave endless-runner (Enter = a mesma)'
$ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
$ptrKey = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secureKey)
try {
    $env:TIRATINTA_KEYSTORE_PASS = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr)
    if ($secureKey.Length -gt 0) { $env:TIRATINTA_KEY_PASS = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptrKey) }
    Write-Host "Gerando o .aab (versionCode $VersionCode). Leva uns 5-10 minutos..." -ForegroundColor Cyan
    $p = Start-Process -FilePath $unity -Wait -PassThru -ArgumentList @(
        '-batchmode', '-quit', '-buildTarget', 'Android',
        '-projectPath', "`"$project`"",
        '-executeMethod', 'AndroidBuild.BuildRelease',
        '-versionCode', $VersionCode,
        '-logFile', "`"$project\Logs\release.log`"")
}
finally {
    Remove-Item Env:\TIRATINTA_KEYSTORE_PASS -ErrorAction SilentlyContinue
    Remove-Item Env:\TIRATINTA_KEY_PASS -ErrorAction SilentlyContinue
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr)
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptrKey)
}

if ($p.ExitCode -eq 0 -and (Test-Path "$project\Builds\TiraTinta.aab")) {
    Write-Host "PRONTO: $project\Builds\TiraTinta.aab" -ForegroundColor Green
} elseif ($p.ExitCode -eq 3) {
    Write-Host "BLOQUEADO: falta cadastrar o app novo no Firebase e/ou AdMob:" -ForegroundColor Red
    Select-String -Path "$project\Logs\release.log" -Pattern "BLOQUEADO" -Encoding UTF8 | Select-Object -Unique -ExpandProperty Line | Write-Host
} else {
    Write-Host "FALHOU (codigo $($p.ExitCode)). Veja Logs\release.log" -ForegroundColor Red
}
