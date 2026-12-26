#Requires -Version 5.1
<#
.SYNOPSIS
  Executa o BrejalVI Beta 0.3 (base Clancy v2.1.0 final, Windows / D3D12,
  thin-LTO estavel) com melhorias de nitidez, streaming e memoria para
  16 GB RAM / 8 GB VRAM sem alterar os arquivos originais do jogo.
#>
param(
    [string]$GameDir = '',
    [switch]$ReuseClancyCache,
    [switch]$ReuseClancySaves,
    [int]$StreamBudgetMB = 2200,
    [int]$CardBudgetMB = 6450,
    [ValidateSet('fsr4-ultraq', 'fsr4-85', 'fsr4-quality', 'fsr4-native', 'xbox-native', 'fsr3-quality')]
    [string]$Preset = 'fsr4-85',
    [ValidateSet('default', 'amd-proxy', 'xess-fg', 'off')]
    [string]$FgMode = 'xess-fg',
    [ValidateSet('series-s', 'series-x')]
    [string]$Console = 'series-s',
    [ValidateSet('30', '40', '60')]
    [string]$FrameRate = '30',
    [ValidateSet('title', '4', '8', '16')]
    [string]$Anisotropy = '16',
    [switch]$NoSkipIntro,
    [switch]$MeasureShaders,
    [switch]$ShaderExtra,
    [switch]$NoLicm,
    [switch]$AmdShaderOpt,
    [switch]$NoMods,
    [switch]$NoKeepDrawn,
    [switch]$PrepareOnly
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($GameDir)) {
    throw "Informe -GameDir com a pasta que contem game_scarlett_master.exe (ou abra pelo BrejalVI-Launcher.exe)."
}

$Exe = Join-Path $PSScriptRoot 'clancy-src-v21\target\release\brejalvi.exe'
if (-not (Test-Path $Exe)) {
    $Exe = Join-Path $PSScriptRoot 'brejalvi.exe'
}
if (-not (Test-Path $Exe)) {
    $Exe = Join-Path $PSScriptRoot 'clancy-src\target\release\brejalvi.exe'
}
if (-not (Test-Path $Exe)) {
    throw "brejalvi.exe nao encontrado em $PSScriptRoot."
}

$ReplaceCandidates = @(
    (Join-Path $PSScriptRoot 'shader-replace'),
    (Join-Path $PSScriptRoot 'bin\shader-replace'),
    (Join-Path $PSScriptRoot 'clancy-src-v21\shader-replace-compiled')
)
$SelectedReplace = $ReplaceCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($SelectedReplace) {
    $env:CLANCY_SHADER_REPLACE = $SelectedReplace
}

$GameExe = Join-Path $GameDir 'game_scarlett_master.exe'
if (-not (Test-Path $GameExe)) {
    throw "Executavel do jogo nao encontrado em $GameExe"
}

$OrigClancy = Join-Path $GameDir 'clancy'
$DataDir = if ($ReuseClancySaves -and (Test-Path (Join-Path $OrigClancy 'data'))) { Join-Path $OrigClancy 'data' } else { Join-Path $PSScriptRoot 'run-data' }
$CacheDir = if ($AmdShaderOpt) {
    Join-Path $PSScriptRoot 'cache-shader-amd-opt'
} elseif ($ShaderExtra -and $NoLicm) {
    Join-Path $PSScriptRoot 'cache-shader-extra-nolicm'
} elseif ($ShaderExtra) {
    Join-Path $PSScriptRoot 'cache-shader-extra'
} elseif ($ReuseClancyCache -and (Test-Path (Join-Path $OrigClancy 'cache'))) {
    Join-Path $OrigClancy 'cache'
} else {
    Join-Path $PSScriptRoot 'run-cache'
}
$LogsDir = Join-Path $PSScriptRoot 'run-logs'
New-Item -ItemType Directory -Force -Path $DataDir, $CacheDir, $LogsDir | Out-Null

# Caminhos basicos e logs
$env:CLANCY_GAME_DIR = $GameDir
$env:CLANCY_DATA_DIR = $DataDir
$env:CLANCY_CACHE_DIR = $CacheDir
$env:CLANCY_DISPLAY_SIZE = 'host'
$env:CLANCY_SKIP_INTRO = if ($NoSkipIntro) { '0' } else { '1' }
if ($NoMods) { $env:CLANCY_NO_MODS = '1' } else { Remove-Item Env:CLANCY_NO_MODS -ErrorAction SilentlyContinue }
$env:CLANCY_PRIORITY = 'above_normal'
$env:CLANCY_MMCSS = '1'
$env:CLANCY_METRICS = Join-Path $LogsDir ("metrics-{0}.csv" -f (Get-Date -Format 'yyyyMMdd-HHmmss'))

# Perfil campeao (18:14) - pacing e memoria (16 GB RAM / 8 GB VRAM)
$env:CLANCY_EVEN_PACING = '1'
$env:CLANCY_PRECISE_SLEEP = '1'     # CreateWaitableTimerExW + spin-tail 150 us
$env:CLANCY_LOW_RAM = '1'           # Modo pouca RAM (16 GB)
$env:CLANCY_PHYS_PRESSURE = '1'     # Reacao por RAM fisica livre
$env:CLANCY_COMMIT_PRESSURE = '1'   # Evita thrashing de page file
$env:CLANCY_SPILL_GUARD = '1'       # Solta heaps vazios cedo em 8 GB VRAM
$env:CLANCY_SMALL_HEAPS = '1'       # Heaps menores (32 MB)
$env:CLANCY_PIPELINE_BLOBS_MEMORY_MB = '128' # Equilibrio: evita tempestade de page faults de 64 MB sem estourar 16 GB RAM como 256 MB
$env:CLANCY_PIPELINE_WAIT_MS = '16' # Limita espera de pipeline nao-critico a 16 ms (evita travadas longas)
$env:CLANCY_KEEP_WORLD_LOAD = '0'   # Nao prende todos os pipelines da carga do mundo na RAM (16 GB)
if ($NoKeepDrawn) {
    $env:CLANCY_KEEP_DRAWN_PIPELINES = '0'  # Impede acumulo de pipes_kept em sessoes longas
} else {
    Remove-Item Env:CLANCY_KEEP_DRAWN_PIPELINES -ErrorAction SilentlyContinue
}

$env:CLANCY_FRAME_RATE = $FrameRate
if ($Anisotropy -eq 'title') {
    Remove-Item Env:CLANCY_ANISOTROPY -ErrorAction SilentlyContinue
} else {
    $env:CLANCY_ANISOTROPY = $Anisotropy
}
$env:CLANCY_ALIAS_PACK_BEST = '1'
$env:CLANCY_GEOMETRY_CHUNK_MB = '2'

# Nivel 1 (sem perda, barreiras e fragmentacao de VRAM)
$env:CLANCY_BARRIER_BATCH = '1'
$env:CLANCY_SLAB_REUSE = '1'

# Melhorias v0.3 sobre base Clancy 2.1.0-test.2 (thin-LTO estavel)
$env:CLANCY_TEX_KEEP_HOT = '1'           # Descarta mips frios antes dos reutilizados
$env:CLANCY_AMD_TRILINEAR_ANISO = '1'    # Sobe samplers trilineares wrap/mirror para 16x AF na AMD
$env:CLANCY_STATIC_ANISO = 'wrap+clamp'  # Sobe samplers estaticos (root signature) para 16x AF
$env:CLANCY_ASYNC_SAVES = '1'            # Grava saves em thread propria sem micro-trava
# Nivel 1.5 (v2.1: otimizacoes de RAM/VRAM sem perda de qualidade)
$env:CLANCY_HEAP_KEEP = '0'              # Solta heaps vazios (16-128 MB) na hora em vez de segurar 2 min
$env:CLANCY_TEXHEAP_MB = '16'            # Heaps menores (16 MB vs 32 MB): metade do espaco vazio retido
$env:CLANCY_TEXHEAP_KEEP_EMPTY = '0'     # Devolve heaps vazios de textura imediatamente
$env:CLANCY_ALLOCATOR = 'segment'        # v2.1.0: Windows Segment Heap (evita +0.7-1.0 GB commit do mimalloc!)
$env:CLANCY_HDR = '0'                    # Forca HDR off (libera VRAM do render target p/ texturas de personagem)
$env:CLANCY_TEXHEAP_COMPACT_MS = '1'     # v2.0: compactacao de heaps <= 1 ms/frame
$env:CLANCY_MIP_CHANGES_APART = '1'      # v2.0: separa mudancas de mip das de buffer
$env:CLANCY_PIECES_READ_IN_PLACE = '1'   # v2.0: le geometria streamed direto da arena
$env:CLANCY_SKIP_TITLE_CLWB = '1'        # v2.0: corta loop CLWB redundante
$env:CLANCY_SLOT_VIEWS_SKIP = '1'        # v2.0: pula tabelas sem views
$env:CLANCY_PIPELINE_ASK_AHEAD = '1'     # v2.0: pede pipeline no bind antes do 1o draw
Remove-Item Env:CLANCY_GPU_DETILE -ErrorAction SilentlyContinue # OFF: suspeito dos quadros P&B

# Rede de seguranca SLAB_REUSE (inspirada no VIctory Bogdy V2.7.0):
# Se uma sessao terminar com erro enquanto SLAB_REUSE=1 estava ativo,
# as proximas 3 partidas rodam automaticamente com CLANCY_SLAB_REUSE=0.
$SlabFallbackFile = Join-Path $LogsDir 'gpu-hang-slab-reuse-off.txt'
$SlabForcedOff = $false
if (Test-Path -LiteralPath $SlabFallbackFile -PathType Leaf) {
    $rawLeft = (Get-Content -LiteralPath $SlabFallbackFile -TotalCount 1 -ErrorAction SilentlyContinue)
    $left = 1
    if ("$rawLeft".Trim() -match '^\d+$') { $left = [Math]::Min([int]"$rawLeft".Trim(), 3) }
    if ($left -gt 1) {
        Set-Content -LiteralPath $SlabFallbackFile -Value ($left - 1) -Encoding ASCII
    } else {
        Remove-Item -LiteralPath $SlabFallbackFile -Force -ErrorAction SilentlyContinue
    }
    if ($left -gt 0) {
        $env:CLANCY_SLAB_REUSE = '0'
        $SlabForcedOff = $true
        Write-Host ("Rede de seguranca: CLANCY_SLAB_REUSE=0 nesta partida (restam {0} antes de voltar ao normal)." -f ([Math]::Max(0, $left - 1))) -ForegroundColor Yellow
    }
}

# Leitura rapida de disco (vencedor de 18:14, sem invalidar cache de shaders)
$env:CLANCY_FAST_BCPACK = '1'
$env:CLANCY_DSTORAGE_WORKERS = '6'

# Remove flags do experimento Beta 0.3 que regrediram memoria/FPS
Remove-Item Env:CLANCY_HOST_MAX_WAVE, Env:CLANCY_PIPELINE_HOLD, Env:CLANCY_PIPELINE_BACKGROUND_THREADS, Env:CLANCY_HOST_FLOAT, Env:CLANCY_QUAD_SWIZZLE, Env:CLANCY_DSTORAGE_STAGING_MB, Env:CLANCY_DSTORAGE_PRIORITY, Env:MIMALLOC_ALLOW_LARGE_OS_PAGES -ErrorAction SilentlyContinue

# Upscaler
Remove-Item Env:CLANCY_UPSCALER, Env:CLANCY_FSR_VERSION, Env:CLANCY_UPSCALER_SCALE, Env:CLANCY_SHARPENING, Env:CLANCY_MIP_BIAS -ErrorAction SilentlyContinue
switch ($Preset) {
    'xbox-native'  { $env:CLANCY_UPSCALER = 'off' }
    'fsr4-ultraq'  { $env:CLANCY_UPSCALER = 'fsr'; $env:CLANCY_FSR_VERSION = '4'; $env:CLANCY_UPSCALER_SCALE = 'ultra quality'; $env:CLANCY_SHARPENING = '0.35'; $env:CLANCY_MIP_BIAS = '-0.38' }
    'fsr4-85'      { $env:CLANCY_UPSCALER = 'fsr'; $env:CLANCY_FSR_VERSION = '4'; $env:CLANCY_UPSCALER_SCALE = '0.85'; $env:CLANCY_SHARPENING = '0.5'; $env:CLANCY_MIP_BIAS = '-0.23' }
    'fsr4-quality' { $env:CLANCY_UPSCALER = 'fsr'; $env:CLANCY_FSR_VERSION = '4'; $env:CLANCY_UPSCALER_SCALE = 'quality'; $env:CLANCY_SHARPENING = '0.35'; $env:CLANCY_MIP_BIAS = '-0.58' }
    'fsr4-native'  { $env:CLANCY_UPSCALER = 'fsr'; $env:CLANCY_FSR_VERSION = '4'; $env:CLANCY_UPSCALER_SCALE = 'native'; $env:CLANCY_SHARPENING = '0.4' }
    'fsr3-quality' { $env:CLANCY_UPSCALER = 'fsr'; $env:CLANCY_FSR_VERSION = '3'; $env:CLANCY_UPSCALER_SCALE = 'quality'; $env:CLANCY_SHARPENING = '0.25'; $env:CLANCY_MIP_BIAS = '-0.58' }
}

# Localiza DLLs de FSR e XeSS sem caminho fixo
$LocalFsr = Join-Path $PSScriptRoot 'bin\fsr'
$OrigFsr = Join-Path $OrigClancy 'bin\fsr'
if (Test-Path $LocalFsr) {
    $env:CLANCY_FSR_PATH = $LocalFsr
} elseif (Test-Path $OrigFsr) {
    $env:CLANCY_FSR_PATH = $OrigFsr
}

$LocalXess = Join-Path $PSScriptRoot 'bin\xess'
$OrigXess = Join-Path $OrigClancy 'bin\xess'
$XessDir = if (Test-Path (Join-Path $LocalXess 'libxess_fg.dll')) { $LocalXess } elseif (Test-Path (Join-Path $OrigXess 'libxess_fg.dll')) { $OrigXess } else { $null }

# Frame Generation
Remove-Item Env:CLANCY_FSR_FG_PROXY, Env:CLANCY_XESS_FG, Env:CLANCY_XESS_PATH, Env:CLANCY_FRAME_GENERATION -ErrorAction SilentlyContinue
switch ($FgMode) {
    'amd-proxy' {
        $env:CLANCY_EVEN_PACING = '0'
        $env:CLANCY_FSR_FG_PROXY = '1'
    }
    'xess-fg' {
        $env:CLANCY_EVEN_PACING = '0'
        $env:CLANCY_FRAME_GENERATION = 'off'
        if ($XessDir) {
            $env:CLANCY_XESS_PATH = $XessDir
            $env:CLANCY_XESS_FG = '2'
        } else {
            Write-Warning "libxess_fg.dll nao encontrada (coloque em bin\xess\). Iniciando sem Frame Gen."
            $FgMode = 'off'
        }
    }
    'off' {
        $env:CLANCY_EVEN_PACING = '0'
        $env:CLANCY_FRAME_GENERATION = 'off'
    }
}

Write-Host "BrejalVI Beta 0.3 | Preset: $Preset | FG: $FgMode | Console: $Console" -ForegroundColor Yellow

# Passes extras de shader (10/10)
if ($ShaderExtra) {
    $env:CLANCY_SHADER_BARRIER_DEDUP = '1'
    $env:CLANCY_SHADER_DOM_LOADS = '1'
    $env:CLANCY_SHADER_MEM_FENCE = '1'
    $env:CLANCY_SHADER_RANGES = '1'
    Remove-Item Env:CLANCY_SHADER_LICM -ErrorAction SilentlyContinue # Desligado na v2.0 (regressao AMD)
    $env:CLANCY_SHADER_GUARDED = '1'
    $env:CLANCY_SHADER_HOIST = '1'
    $env:CLANCY_SHADER_WAVE_UNIFORM = '1'
    $env:CLANCY_SHADER_LEGACY_MUL = '1'
    $env:CLANCY_SHADER_BOUNDED_LOOPS = '1'
} else {
    foreach ($v in @('CLANCY_SHADER_BARRIER_DEDUP','CLANCY_SHADER_DOM_LOADS','CLANCY_SHADER_MEM_FENCE','CLANCY_SHADER_RANGES','CLANCY_SHADER_LICM','CLANCY_SHADER_GUARDED','CLANCY_SHADER_HOIST','CLANCY_SHADER_WAVE_UNIFORM','CLANCY_SHADER_LEGACY_MUL','CLANCY_SHADER_BOUNDED_LOOPS')) {
        Remove-Item "Env:$v" -ErrorAction SilentlyContinue
    }
}

# Nivel 2 (leituras avancadas vencedoras: wide loads, uniform loads, FP16 nativo, etc.)
if ($AmdShaderOpt) {
    $env:CLANCY_WIDE_LOADS = '1'
    $env:CLANCY_UNIFORM_LOADS = '1'
    Remove-Item Env:CLANCY_NATIVE_F16 -ErrorAction SilentlyContinue # Desligado na v2.0 (regressao AMD)
    $env:CLANCY_NATIVE_BIT_OPS = '1'
    $env:CLANCY_LDS_BATCH = '1'
    $env:CLANCY_SHADER_LOWER_OPT = '1'
} else {
    foreach ($v in @('CLANCY_WIDE_LOADS','CLANCY_UNIFORM_LOADS','CLANCY_NATIVE_F16','CLANCY_NATIVE_BIT_OPS','CLANCY_LDS_BATCH','CLANCY_SHADER_LOWER_OPT')) {
        Remove-Item "Env:$v" -ErrorAction SilentlyContinue
    }
}

if ($MeasureShaders) {
    $env:CLANCY_CARD_TIMES = '1'
    $env:CLANCY_CARD_TIMES_CSV = Join-Path $LogsDir 'card-times.csv'
} else {
    Remove-Item Env:CLANCY_CARD_TIMES, Env:CLANCY_CARD_TIMES_CSV -ErrorAction SilentlyContinue
}

if ($Console -eq 'series-x') {
    $env:CLANCY_RESOLUTION = '1920x1080'
} else {
    Remove-Item Env:CLANCY_RESOLUTION -ErrorAction SilentlyContinue
}

if ($PrepareOnly) {
    $env:CLANCY_PREPARE_ONLY = '1'
    $env:CLANCY_PRELOAD_THREADS = '8' # Limite seguro AMD (dobro do padrao 4 em 16 GB RAM)
    Write-Host "=== MODO PREPARAR SHADERS ===" -ForegroundColor Magenta
    Write-Host "Compilando e salvando o cache de shaders e pipelines com suas flags atuais (8 threads)." -ForegroundColor Yellow
    Write-Host "A janela fechara sozinha quando concluir (nao precisa abrir o menu do jogo)." -ForegroundColor Yellow
} else {
    Remove-Item Env:CLANCY_PREPARE_ONLY, Env:CLANCY_PRELOAD_THREADS -ErrorAction SilentlyContinue
}

Write-Host "Iniciando (stream=${StreamBudgetMB}MB, card=${CardBudgetMB}MB) | SLAB_REUSE=$($env:CLANCY_SLAB_REUSE) | Cache: $CacheDir" -ForegroundColor Cyan
Write-Host "Metricas em: $LogsDir" -ForegroundColor DarkGray

$StallsLog = Join-Path $DataDir 'stalls.log'
$StallBefore = if (Test-Path $StallsLog) { (Get-Item $StallsLog).LastWriteTimeUtc } else { [datetime]::MinValue }

& $Exe run --lang pt-BR --console $Console --execute --stream-budget $StreamBudgetMB --card-budget $CardBudgetMB $GameExe
$rc = $LASTEXITCODE

$StallAfter = if (Test-Path $StallsLog) { (Get-Item $StallsLog).LastWriteTimeUtc } else { [datetime]::MinValue }
$HadNewStall = $StallAfter -gt $StallBefore
if (-not $SlabForcedOff -and $env:CLANCY_SLAB_REUSE -eq '1' -and ($rc -ne 0 -or $HadNewStall)) {
    Set-Content -LiteralPath $SlabFallbackFile -Value '3' -Encoding ASCII
    Write-Host "Aviso: encerramento anormal/stall detectado (RC=$rc). Proximas 3 partidas rodarao com CLANCY_SLAB_REUSE=0 automaticamente." -ForegroundColor Yellow
}

exit $rc
