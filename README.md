# BrejalVI Beta 0.1

Fork customizado para **Windows / D3D12**, baseado em **`ka1qux/clancy-larp`** (GPL-3.0-or-later), compilado com **`Fat-LTO` + `x86-64-v3` (AVX2/BMI2/FMA)**, com foco em estabilidade de frame pacing, uso controlado de RAM/VRAM (16 GB RAM / 8 GB VRAM) e launcher gráfico moderno (`BrejalVI-Launcher`).

> **Aviso legal:** este repositório **não contém** arquivos do jogo, saves, caches de shader nem DLLs proprietárias de terceiros.

## O que foi otimizado na Beta 0.1
- **Binário enxuto e mais rápido (`24,1 MB`):** `lto = "fat"` + `-C target-cpu=x86-64-v3` (inlining completo entre `clancy-hle ↔ clancy-gpu ↔ clancy-shader`).
- **Frame pacing de alta precisão:** timer nativo Windows `CreateWaitableTimerExW` (`CREATE_WAITABLE_TIMER_HIGH_RESOLUTION`) + *spin-tail* híbrido de 150 µs (`frame.rs`).
- **Gerenciamento de memória para PCs de 16 GB RAM / 8 GB VRAM:** reação dupla por RAM física livre (`lowram.rs`), cache de blobs reduzido (`128 MB`), *spill guard* mais rápido (`cardmem.rs`) e liberação priorizada do maior *heap* vazio (`heaps.rs`).
- **Leituras gráficas e de disco otimizadas sem perda visual:**
  - `CLANCY_BARRIER_BATCH=1` + `CLANCY_SLAB_REUSE=1`.
  - `CLANCY_FAST_BCPACK=1` + `CLANCY_DSTORAGE_WORKERS=6`.
  - `CLANCY_WIDE_LOADS=1`, `CLANCY_UNIFORM_LOADS=1`, `CLANCY_NATIVE_F16=1`, `CLANCY_NATIVE_BIT_OPS=1`, `CLANCY_LDS_BATCH=1`, `CLANCY_SHADER_LOWER_OPT=1` + 10 passes `CLANCY_SHADER_*`.
- **`BrejalVI-Launcher` (WinForms):** interface moderna com 3 perfis rápidos (`Max FPS`, `Equilibrado`, `Visual Alto` — incluindo `small_cull_threshold = 4`, `crowd/traffic = 50%`, `texture_upgrades_a_frame = 1`, `tree_tessellation_enabled = off`) e leitura automática das métricas em `run-logs\`.

## Resultados medidos (RX 7600 8 GB, Ryzen 7 3800X, 16 GB RAM, 1080p)
No perfil **`Equilibrado` (`FSR 4 0.85x` + `XeSS FG 2x`)**, com cache quente em cenas equivalentes (~6.7k `draws`):

| Métrica | Antes (`12:05`) | Teste 1 (`12:23`) | Leituras+ (`13:19`) | **Beta 0.1 Final (`18:14`)** |
|---|---:|---:|---:|---:|
| FPS médio base (mostrado) | 22,5 (~45) | 23,1 (~46) | 24,8 (~50) | **27,0 (~54)** |
| FPS p50 base (mostrado) | 23,3 (~47) | 24,2 (~48) | 26,2 (~52) | **28,9 (~58)** |
| 1% low (FPS / p99) | 15,5 / 64,3 ms | 14,8 / 67,5 ms | 16,9 / 59,2 ms | **19,4 / 51,6 ms** |
| Oscilação `> 6 ms` | 30,6% | 26,8% | 16,8% | **8,5%** |
| Frames `> 50 ms` | 12,76% | 16,07% | 6,80% | **1,36%** |
| VRAM pico | 6.854 MB | 6.531 MB | 6.306 MB | **6.288 MB** |
| RAM commit pico | 15.330 MB | 15.385 MB | 14.991 MB | **14.984 MB** |

*(A primeira abertura sempre é mais lenta porque gera o cache de shaders local.)*

## Como usar a Release pronta
1. Baixe `BrejalVI-Beta-0.1.zip` na aba **Releases**.
2. Extraia e abra `BrejalVI-Launcher.exe`.
3. Selecione a pasta do jogo em **Procurar** (`game_scarlett_master.exe`).
4. Clique em **JOGAR** (recomenda-se **Above 4G Decoding + CSM Disabled + Re-Size BAR** na BIOS).

## Como compilar do código-fonte
- **Rust (`brejalvi.exe`):** dentro de `clancy-src/`, rode com `RUSTFLAGS="-C target-cpu=x86-64-v3"` e `cargo build --release -p clancy` (Windows + MSVC Build Tools + Rust).
- **Launcher (`BrejalVI-Launcher.exe`):** compile `launcher-src/BrejalVILauncher.cs` com `.NET Framework csc.exe` e `/win32icon:launcher-src\logo.ico`.

## Créditos e Licença
- Baseado em **`ka1qux/clancy-larp`** (licença **GPL-3.0-or-later** — veja `LICENSE` e `NOTICE`).
- Algumas ideias de *pacing* e pressão de memória inspiradas em **`PengVIn`** (referência conceitual), `tree_tessellation_enabled = off` e `Fat-LTO + x86-64-v3` inspirados em **`larp-more-better`** e **`victory-bogdy`**.
