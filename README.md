# BrejalVI Beta 0.1

**BrejalVI Beta 0.1** é um fork experimental de camada de compatibilidade para **Windows / D3D12** (baseado em **`ka1qux/clancy-larp`**, licença **GPL-3.0-or-later**), focado em rodar com mais estabilidade, menor uso de memória e melhor fluidez em PCs intermediários — especialmente placas de **8 GB VRAM** e **16 GB de RAM**.

O projeto traz:
- Binário **`brejalvi.exe`** enxuto (**24,1 MB**), compilado com **`Fat-LTO` + `x86-64-v3`** (`AVX2/BMI2/FMA`).
- **`BrejalVI-Launcher.exe`**, launcher gráfico moderno com **3 perfis rápidos** (`Max FPS`, `Equilibrado`, `Visual Alto`) e leitura automática das métricas em CSV.
- Ajustes de *frame pacing*, pressão de memória e leituras gráficas sem perda visual.

> **Aviso legal:** este repositório e suas *Releases* **não contêm** arquivos do jogo, saves, caches de shader nem DLLs proprietárias de terceiros. Cada usuário deve fornecer sua própria cópia legal dos arquivos do jogo (`game_scarlett_master.exe`).

---

## Projetos usados como referência

- **[`ka1qux/clancy-larp`](https://github.com/ka1qux/clancy-larp)** *(base do fork — GPL-3.0-or-later)*
  Motor principal D3D12 / DXIL / DirectStorage e estrutura base do tradutor. Consulte `LICENSE` e `NOTICE` para os créditos completos do projeto base.
- **`PengVIn`** *(referência conceitual — Linux/Vulkan/SPIR-V)*
  Inspirou o *sleep* híbrido com *spin-tail* de 150 µs (`frame.rs`), o modelo duplo de pressão por RAM física livre (`lowram.rs`), o *spill guard* mais rápido (`cardmem.rs`) e a liberação priorizada do maior *heap* vazio (`heaps.rs`).
- **[`larp-more-better`](https://github.com/larp-more-better/larp-more-better)** *(`v0.8.1` — referência conceitual)*
  Inspirou `tree_tessellation_enabled = off` nos perfis rápidos e o uso de **`Fat-LTO` + `x86-64-v3`** na compilação de *release*.
- **`victory-bogdy`** *(`V2.6` — referência conceitual para AMD)*
  Referência de compilação `x86-64-v3` e comportamento de flags em drivers AMD (incluindo observações de estabilidade sobre `SLAB_REUSE`).
- **`skuza-oss/vodka`** *(`v0.9.0` — referência conceitual)*
  Inspirou o uso do timer nativo de alta resolução do Windows (`CreateWaitableTimerExW` com `CREATE_WAITABLE_TIMER_HIGH_RESOLUTION`) e os perfis rápidos direto no launcher.

---

## Otimizações incluídas na Beta 0.1

- **Build otimizado (`24,1 MB`):** `lto = "fat"` + `-C target-cpu=x86-64-v3` (inlining completo entre `clancy-hle ↔ clancy-gpu ↔ clancy-shader`).
- **Frame pacing de alta precisão:** `CreateWaitableTimerExW` (`HIGH_RESOLUTION`) + *spin-tail* híbrido de 150 µs (`frame.rs`).
- **Gerenciamento de memória para 16 GB RAM / 8 GB VRAM:** reação por RAM física livre (`lowram.rs`), cache de blobs reduzido (`128 MB`), *spill guard* mais rápido (`cardmem.rs`) e liberação priorizada do maior *heap* vazio (`heaps.rs`).
- **Leituras gráficas e de disco sem perda visual:**
  - `CLANCY_BARRIER_BATCH=1` + `CLANCY_SLAB_REUSE=1`
  - `CLANCY_FAST_BCPACK=1` + `CLANCY_DSTORAGE_WORKERS=6`
  - `CLANCY_WIDE_LOADS=1`, `CLANCY_UNIFORM_LOADS=1`, `CLANCY_NATIVE_F16=1`, `CLANCY_NATIVE_BIT_OPS=1`, `CLANCY_LDS_BATCH=1`, `CLANCY_SHADER_LOWER_OPT=1` + 10 passes `CLANCY_SHADER_*`
- **Ajustes equilibrados de `draws` e streaming nos perfis rápidos:** `small_cull_threshold = 4`, `crowd_density = 50%`, `traffic_density = 50%`, `texture_upgrades_a_frame = 1`, `tree_tessellation_enabled = off`.

---

## Resultados medidos

Testes em **AMD Radeon RX 7600 (8 GB)**, **Ryzen 7 3800X**, **16 GB RAM**, **1080p**, perfil **`Equilibrado` (`FSR 4 0.85x` + `XeSS FG 2x`)**, cache quente em cenas equivalentes (~6.7k `draws`):

| Métrica | Antes (`12:05`) | Teste 1 (`12:23`) | Leituras+ (`13:19`) | **Beta 0.1 Final (`18:14`)** |
|---|---:|---:|---:|---:|
| FPS médio base (na tela) | 22,5 (~45) | 23,1 (~46) | 24,8 (~50) | **27,0 (~54)** |
| FPS p50 base (na tela) | 23,3 (~47) | 24,2 (~48) | 26,2 (~52) | **28,9 (~58)** |
| 1% low (FPS / p99) | 15,5 / 64,3 ms | 14,8 / 67,5 ms | 16,9 / 59,2 ms | **19,4 / 51,6 ms** |
| Oscilação `> 6 ms` | 30,6% | 26,8% | 16,8% | **8,5%** |
| Frames `> 50 ms` | 12,76% | 16,07% | 6,80% | **1,36%** |
| VRAM pico | 6.854 MB | 6.531 MB | 6.306 MB | **6.288 MB** |
| RAM commit pico | 15.330 MB | 15.385 MB | 14.991 MB | **14.984 MB** |

*(A primeira abertura sempre é mais lenta porque compila o cache de shaders local. Os números acima são de sessões já aquecidas.)*

---

## Passo a passo para instalar e jogar

### Pré-requisitos
- **Windows 10/11 64-bit** com boot em modo **UEFI (GPT)**
- **CPU** com suporte a **AVX2 / BMI2 / FMA (`x86-64-v3`)**
- **GPU** com suporte a Direct3D 12 (recomendado **8 GB+ VRAM**)
- **RAM:** 16 GB recomendados
- Drivers da placa de vídeo atualizados e [Visual C++ Redistributable x64](https://aka.ms/vs/17/release/vc_redist.x64.exe)

### Instalação
1. **Baixe a Release:** acesse [**Releases → `v0.1-beta`**](https://github.com/BrejalVI/BrejalVI-Beta/releases/latest) e baixe **`BrejalVI-Beta-0.1.zip`** (~25,5 MB).
2. **Extraia o `.zip`:** coloque a pasta extraída em um local simples (ex.: `C:\Jogos\BrejalVI-Beta-0.1`). **Não** execute direto de dentro do `.zip`.
3. **Abra o launcher:** dê duplo clique em **`BrejalVI-Launcher.exe`**.
4. **Selecione a pasta do jogo:** clique em **Procurar** e aponte para a pasta que contém **`game_scarlett_master.exe`**. *(Nenhum arquivo original do jogo é modificado.)*
5. **DLLs opcionais (FSR / XeSS):**
   - Se a pasta do jogo já tiver `clancy\bin\fsr` e `clancy\bin\xess`, o script detecta **automaticamente**.
   - Caso contrário, coloque as DLLs do AMD FidelityFX em `bin\fsr\` e as do Intel XeSS FG (`libxess_fg.dll` e `libxell.dll`) em `bin\xess\` ao lado do launcher. Se `libxess_fg.dll` não estiver presente, o launcher inicia automaticamente **sem Frame Gen**.
6. **Escolha um perfil rápido na aba `Gráficos`:**
   - **`Equilibrado`** *(recomendado)*: `FSR 4 0.85x` + `XeSS FG 2x` + leituras avançadas.
   - **`Max FPS`**: `FSR 4 Quality` + `XeSS FG 2x` (mais leve para placas de 8 GB).
   - **`Visual Alto`**: `FSR 4 Native AA` (`1080p` real) + `XeSS FG 2x`.
7. **Clique em `JOGAR`:**
   - Na **1ª abertura**, o port vai compilar e salvar os shaders na pasta `cache-shader-amd-opt\` (pode levar alguns minutos e ter travadinhas iniciais).
   - Da **2ª abertura em diante**, já abre com cache quente e muito mais estável!

### Atalhos dentro do jogo
- **`F9`** — Painel de desempenho (FPS, frametime, VRAM, RAM)
- **`F10`** — Menu gráfico dentro do jogo
- **`Alt + Enter`** — Alternar tela cheia / janela

---

## Configurações recomendadas na BIOS

Essas opções liberam o acesso completo da CPU à VRAM da placa de vídeo (**Resizable BAR / AMD Smart Access Memory**). Sem isso, o sistema fica preso a janelas antigas de **256 MB**, e os caminhos diretos de VRAM do port (`CLANCY_FED_MAPPED` e `CLANCY_BUFOBJ_MAPPED`) não ativam.

### Antes de mexer na BIOS
- Aperte `Win + R`, digite **`msinfo32`** e verifique a linha **`Modo da BIOS`**:
  - Precisa estar **`UEFI`** (e o disco do Windows em formato **GPT**).
  - *Atenção:* se estiver em **`Herdado` (Legacy)**, **não** desligue o CSM antes de converter o Windows para GPT/UEFI, senão o PC pode não dar boot até religar o CSM.

### O que ativar na BIOS
Reinicie o PC e entre na BIOS (geralmente **`Del`** ou **`F2`**):

1. **`Above 4G Decoding`** → **`Enabled`**
2. **`CSM Support`** *(Compatibility Support Module)* → **`Disabled`**
3. **`Re-Size BAR Support`** *(ou Smart Access Memory)* → **`Enabled`** *(em placas **Gigabyte**, só existe **`Auto`** e `Disabled` — deixe em **`Auto`**, que é o modo ativo!)*
4. Salve e saia (**`F10`**).

### Onde achar em cada marca (nomes mais comuns)
- **Gigabyte / AORUS:** `Settings → IO Ports` (`Above 4G Decoding`, `Re-Size BAR Support = Auto`) e `Boot → CSM Support = Disabled`
- **ASUS:** `Advanced → PCI Subsystem Settings` (`Above 4G Decoding`, `Re-Size BAR Support = Auto/Enabled`) e `Boot → CSM = Disabled`
- **MSI:** `Settings → Advanced → PCIe/PCI Subsystem Settings` (`Above 4G Decoding`, `Re-Size BAR Support = Enabled`) e `Boot → UEFI`
- **ASRock:** `Advanced → PCI Configuration` (`Above 4G Decoding`, `C.A.M. / Clever Access Memory = Enabled`) e `Boot → CSM = Disabled`

### Como confirmar se deu certo no Windows
- **Gerenciador de Dispositivos** → *Adaptadores de vídeo* → sua GPU → aba *Recursos*: deve aparecer **`Intervalo de Memória Grande`** (*Large Memory Range*) em vez de só `256 MB`.
- **AMD Adrenalin** *(placas Radeon)*: *Desempenho → Ajustando → **AMD SmartAccess Memory*** deve mostrar **Ativado**.
- **GPU-Z:** campo **Resizable BAR** deve aparecer **`Enabled`**.

*(Dica extra para quem usa AMD Adrenalin: certifique-se de que **Radeon Boost**, **Chill** e **FRTC** estão desligados para não travar o FPS artificialmente.)*

---

## Como compilar do código-fonte

- **Motor Rust (`brejalvi.exe`):** dentro de `clancy-src/`, com Rust + Visual Studio Build Tools C++:
  ```powershell
  $env:RUSTFLAGS = '-C target-cpu=x86-64-v3'
  cargo build --release -p clancy
  ```
- **Launcher (`BrejalVI-Launcher.exe`):** compile `launcher-src/BrejalVILauncher.cs` usando o `csc.exe` do .NET Framework com `/win32icon:launcher-src\logo.ico`.

---

## Licença

Distribuído sob **GPL-3.0-or-later**, mantendo `LICENSE` e `NOTICE` originais do projeto base **`ka1qux/clancy-larp`**.
