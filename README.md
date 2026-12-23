# BrejalVI Beta 0.2

**BrejalVI Beta 0.2** é um fork experimental de camada de compatibilidade para **Windows / D3D12** (baseado em **`ka1qux/clancy-larp`**, licença **GPL-3.0-or-later**), focado em estabilidade, menor uso de memória e fluidez em placas de **8 GB VRAM** e **16 GB de RAM**.

> **Aviso legal:** este repositório e suas *Releases* **não contêm** arquivos do jogo, saves, caches de shader nem DLLs proprietárias de terceiros. Cada usuário deve fornecer sua própria cópia legal dos arquivos do jogo (`game_scarlett_master.exe`).

---

## Como baixar (Update ou Full)

Acesse [**Releases → `v0.2-beta`**](https://github.com/BrejalVI/BrejalVI-Beta/releases/latest):

- **Já tem uma versão antiga (`v0.1-beta`)?**
  Baixe **`BrejalVI-Beta-v0.2-update.zip`**, extraia dentro da sua pasta antiga e clique em **Substituir os arquivos no destino**. *(Não sobrescreve `launcher-settings.ini`, seus saves em `run-data\` nem seu cache de shaders!)*
- **Primeira instalação?**
  Baixe **`BrejalVI-Beta-v0.2-full.zip`**, extraia em uma pasta simples e abra **`BrejalVI-Launcher.exe`**.

---

## Novidades da Beta 0.2
- **Correção de estabilidade (`AppHangB1`):** retorno do binário para **`lto = "thin"`** (`31.007.744 bytes`), eliminando o travamento de 20 s (`PipelineWait`) observado com `Fat-LTO + x86-64-v3` na `v0.1-beta`.
- **Rede de segurança automática de `CLANCY_SLAB_REUSE`** *(inspirada no `VIctory Bogdy V2.7.0`)*: se uma sessão encerrar com erro ou *stall* enquanto `SLAB_REUSE=1` estiver ativo, as próximas **3 partidas** rodam automaticamente com `CLANCY_SLAB_REUSE=0` (e depois voltam ao normal sozinhas).
- **Orçamentos e pipelines equilibrados para 16 GB RAM / 8 GB VRAM:** padrão **`StreamBudgetMB = 2200`** e **`CardBudgetMB = 6800`**, com **`CLANCY_PIPELINE_BLOBS_MEMORY_MB=128`** e **`CLANCY_PIPELINE_WAIT_MS=16`** (reduz travadas longas de recarregamento sem estourar os 16 GB de RAM) e botão **`Enxugar Pipelines`** na aba **Ferramentas**.
- **Preset `Equilibrado` revisado para sessões longas (16 GB RAM / 8 GB VRAM):** FSR 4 `0.85x` (nitidez **`0.5`**), `texture_level_bias = default`, `texture_distance_all = default`, `texture_upgrades_a_frame = 5`, `people_texture_limit = high`, `people_props_texture_limit = high`, `texture_distance_hd_models = 1.5`, `hair_gpu_memory_budget = default`, `hair_simulation_quality = default`, `subsurface_scatter_quality = default` e **`no_keep_drawn = 1`** (liberação automática de pipelines antigos para não passar de 16 GB de RAM após horas jogando).

---

## Projetos usados como referência

- **[`ka1qux/clancy-larp`](https://github.com/ka1qux/clancy-larp)** *(base do fork — GPL-3.0-or-later)*
- **`PengVIn`** *(referência conceitual: sleep híbrido, pressão por RAM física, spill guard e liberação de heaps)*
- **[`larp-more-better`](https://github.com/larp-more-better/larp-more-better)** *(`v0.8.1` — referência conceitual)*
- **`victory-bogdy`** *(`V2.6` / `V2.7.0` — rede de segurança de `SLAB_REUSE` em drivers AMD)*
- **`skuza-oss/vodka`** *(`v0.9.0` — `CreateWaitableTimerExW` e perfis rápidos no launcher)*

---

## Passo a passo para instalar e jogar (versão Full)

1. Baixe **`BrejalVI-Beta-v0.2-full.zip`** em [**Releases**](https://github.com/BrejalVI/BrejalVI-Beta/releases/latest) e extraia (ex.: `C:\Jogos\BrejalVI-Beta-0.2`).
2. Abra **`BrejalVI-Launcher.exe`**.
3. Clique em **Procurar** e aponte para a pasta que contém **`game_scarlett_master.exe`**.
4. **DLLs opcionais (FSR / XeSS):** detectadas automaticamente em `clancy\bin\fsr` e `clancy\bin\xess` (ou coloque em `bin\fsr\` e `bin\xess\` ao lado do launcher). Sem `libxess_fg.dll`, inicia automaticamente sem Frame Gen.
5. Na aba **Gráficos**, escolha **`Equilibrado`** *(recomendado)*, **`Max FPS`** ou **`Visual Alto`**.
6. Clique em **`JOGAR`** *(a 1ª abertura compila o cache de shaders local; a partir da 2ª já abre quente)*.

**Atalhos:** `F9` painel de desempenho • `F10` menu gráfico • `Alt+Enter` tela cheia.

---

## Configurações recomendadas na BIOS (Resizable BAR / SAM)

> **Antes:** pressione `Win+R` → `msinfo32` e confira se **`Modo da BIOS`** está em **`UEFI`** (disco em **GPT**). Não desligue o CSM se estiver em `Herdado` (Legacy).

1. **`Above 4G Decoding`** → **`Enabled`**
2. **`CSM Support`** → **`Disabled`**
3. **`Re-Size BAR Support` / `Smart Access Memory`** → **`Enabled`** *(em placas **Gigabyte**, deixe **`Auto`**, pois não existe `Enabled`)*
4. Salve com **`F10`**.

Para confirmar no Windows: **Gerenciador de Dispositivos → Adaptadores de vídeo → GPU → Recursos** deve exibir **`Intervalo de Memória Grande`** (*Large Memory Range*) em vez de `256 MB` (ou `Enabled` no **GPU-Z** / **AMD Adrenalin → SmartAccess Memory**).

---

## Como compilar do código-fonte

- **Rust (`brejalvi.exe`):** em `clancy-src/`, rode `cargo build --release -p clancy` (Windows + MSVC Build Tools + Rust).
- **Launcher (`BrejalVI-Launcher.exe`):** compile `launcher-src/BrejalVILauncher.cs` com `.NET Framework csc.exe` e `/win32icon:launcher-src\logo.ico`.

## Licença

Distribuído sob **GPL-3.0-or-later**, mantendo `LICENSE` e `NOTICE` originais do projeto base **`ka1qux/clancy-larp`**.
