# Banco isolado, apenas para desenvolver neste computador Windows.
$ErrorActionPreference = 'Stop'
$projeto = $PSScriptRoot
$local = Join-Path $projeto '.local'
$dados = Join-Path $local 'mysql'
$mysql = Join-Path $env:ProgramFiles 'MySQL\MySQL Server 8.0\bin\mysqld.exe'
$porta = 33306
if (!(Test-Path -LiteralPath $mysql)) { throw 'MySQL Server 8.0 não encontrado. Consulte o README para configurar outro servidor local.' }
New-Item -ItemType Directory -Force $local | Out-Null
$arquivoPid = Join-Path $local 'mysql.pid'
if (Test-Path -LiteralPath $arquivoPid) {
    $idBanco = Get-Content -LiteralPath $arquivoPid -TotalCount 1
    $processo = Get-Process -Id $idBanco -ErrorAction SilentlyContinue
    if ($processo -and $processo.ProcessName -eq 'mysqld') {
        Write-Host "O MySQL do desafio já está rodando na porta $porta."
        return
    }
    Remove-Item -LiteralPath $arquivoPid
}
if (!(Test-Path (Join-Path $dados 'mysql.ibd'))) {
    $logInit = Join-Path $local 'mysql-init.log'
    & $mysql --no-defaults --initialize-insecure "--datadir=$dados" "--log-error=$logInit"
    if ($LASTEXITCODE) { throw "Falha na inicialização. Veja: $logInit" }
}
$primeiroAcesso = Join-Path $local 'primeiro-acesso.txt'
$init = Join-Path $local 'primeiro-inicio.sql'
if (!(Test-Path -LiteralPath $primeiroAcesso)) {
    $senhaBanco = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(24))
    $senhaRoot = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(24))
    $senhaAdmin = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(12))
    $sql = @"
CREATE DATABASE IF NOT EXISTS lanchonete_sprint3 CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;
CREATE USER IF NOT EXISTS 'lanchonete'@'127.0.0.1' IDENTIFIED BY '$senhaBanco';
ALTER USER 'lanchonete'@'127.0.0.1' IDENTIFIED BY '$senhaBanco';
GRANT ALL PRIVILEGES ON lanchonete_sprint3.* TO 'lanchonete'@'127.0.0.1';
ALTER USER 'root'@'localhost' IDENTIFIED BY '$senhaRoot';
"@
    Set-Content -LiteralPath $init -Value $sql -Encoding utf8NoBOM
}
$argsBanco = @('--no-defaults', ('--datadir="{0}"' -f $dados), "--port=$porta",
    '--bind-address=127.0.0.1','--mysqlx=OFF', ('--pid-file="{0}"' -f $arquivoPid),
    ('--log-error="{0}"' -f (Join-Path $local 'mysql.log')))
if (Test-Path -LiteralPath $init) { $argsBanco += ('--init-file="{0}"' -f $init) }
$proc = Start-Process -FilePath $mysql -ArgumentList $argsBanco -WindowStyle Hidden -PassThru
$pronto = $false
for ($i=0; $i -lt 40; $i++) {
    if ($proc.HasExited) { break }
    $tcp = [Net.Sockets.TcpClient]::new()
    try { $tcp.Connect('127.0.0.1',$porta); $pronto=$true; break } catch {} finally { $tcp.Dispose() }
    Start-Sleep -Milliseconds 500
}
if (!$pronto -or $proc.HasExited) { throw 'O MySQL isolado não iniciou. Veja .local/mysql.log.' }
if ($senhaBanco) {
    Remove-Item -LiteralPath $init
    $arquivoProjeto = Join-Path $projeto 'Lanchonete.Api\Lanchonete.Api.csproj'
    $config = @{
        'ConnectionStrings:Lanchonete' = "Server=127.0.0.1;Port=$porta;Database=lanchonete_sprint3;User ID=lanchonete;Password=$senhaBanco;SslMode=Required;"
        'Banco:AplicarMigracoes' = 'true'
        'Admin:Email' = 'admin@balcao.local'
        'Admin:Senha' = $senhaAdmin
    }
    foreach ($par in $config.GetEnumerator()) {
        dotnet user-secrets set $par.Key $par.Value --project $arquivoProjeto | Out-Null
        if ($LASTEXITCODE) { throw "Não foi possível salvar $($par.Key) nos segredos locais." }
    }
    Set-Content -LiteralPath $primeiroAcesso -Value @('Admin local (não compartilhe nem versione)', 'E-mail: admin@balcao.local', "Senha: $senhaAdmin") -Encoding utf8NoBOM
}
Write-Host "Banco isolado pronto em 127.0.0.1:$porta. Abra Lanchonete.sln e pressione F5."
