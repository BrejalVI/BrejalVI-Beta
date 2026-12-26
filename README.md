# BrejalVI Beta 0.3.1

**BrejalVI Beta 0.3.1** é um fork experimental de camada de compatibilidade para **Windows / D3D12** baseado em **`ka1qux/clancy-larp v2.1.0` FINAL** (`1409975c`, licença **GPL-3.0-or-later**), focado em qualidade de imagem, estabilidade, menor uso de RAM/VRAM e ótima fluidez em placas de **8 GB VRAM** e **16 GB de RAM**.

> **Aviso legal:** este repositório e suas *Releases* **não contêm** arquivos do jogo, saves, caches de shader nem DLLs proprietárias de terceiros. Cada usuário deve fornecer sua própria cópia legal dos arquivos do jogo (`game_scarlett_master.exe`).

---

## Como baixar (Update ou Full)

Acesse [**Releases → `v0.3.1-beta`**](https://github.com/BrejalVI/BrejalVI-Beta/releases/latest):

- **Já tem a `v0.1-beta`, `v0.2-beta` ou `v0.3-beta`?**
  Baixe **`BrejalVI-Beta-v0.3.1-update.zip`**, extraia dentro da sua pasta antiga e clique em **Substituir os arquivos no destino**. *(Preserva `launcher-settings.ini`, seus saves em `run-data\` e suas DLLs em `bin\`! Se estiver vindo da `v0.3-beta`, desmarque **"Leituras avançadas (só NVIDIA/teste)"** e ajuste **VRAM** para **`6450`** no launcher.)*
- **Primeira instalação?**
  Baixe **`BrejalVI-Beta-v0.3.1-full.zip`**, extraia em uma pasta simples e abra **`BrejalVI-Launcher.exe`**.

---

## Novidades da Beta 0.3.1
- **Atualizado para `ka1qux/clancy-larp v2.1.0` FINAL (`1409975c`, `lto = "thin"` estável):**
  - **Correção das filas de threads (`queue put`):** derrubou travadas fortes em **-37,5%** (`0,16% → 0,10%`), elevou **`1% low` (`14,9 → 17,0`)** e reduziu `p99` em **`-8,5 ms`** em teste real de 30 minutos (`22.686` frames).
  - **`+216` variantes extras** de pipeline pré-carregadas na inicialização (`0` shaders alterados).
  - **Reenvio automático** de dados quando a RAM do PC aperta e proteção contra segundo heap vazio em 16 GB.
  - **Rebrand completo `BrejalVI Beta v0.3`:** menu `F10`, painel `F9`, barra de título, avisos, calibrador HDR, capturas de tela, `controls.ini` e traduções.
- **Correção visual em placas AMD + menos RAM/VRAM sem perda de qualidade:**
  - **`amd_shader_opt = 0` por padrão:** desativa as 5 flags padrão de NVIDIA (`WIDE_LOADS`, `UNIFORM_LOADS`, `NATIVE_BIT_OPS`, `LDS_BATCH`, `SHADER_LOWER_OPT`) que causavam borrões/névoa dentro de ambientes internos na AMD.
  - **`CLANCY_ALLOCATOR=segment`** *(Windows Segment Heap — evita `+0,7–1,0 GB` de commit do `mimalloc`)*
  - **`CLANCY_HEAP_KEEP=0`**, **`CLANCY_TEXHEAP_MB=16`**, **`CLANCY_TEXHEAP_KEEP_EMPTY=0`** *(cortou **`-720 MB`** do pico de RAM real e **`-121 MB`** do pico de VRAM, mantendo `mips_late = 0` e mais texturas residentes!)*
  - **`CLANCY_HDR=0`** *(desativa HDR para liberar VRAM direto para texturas de personagem)*
  - **`card_mb = 6450`** *(elimina estouro acima do orçamento real do Windows em placas de 8 GB)*
  - **`CLANCY_PIPELINE_BLOBS_MEMORY_MB=128`** *(elimina tempestades de page faults)*
- **`BrejalVI-Launcher.exe` Beta 0.3.1:**
  - Todos os presets agora mantêm **`"Leituras avançadas (só NVIDIA/teste)"`** **desmarcada** automaticamente.
  - Rótulo corrigido para **`"Shader-Extra (passes seguros AMD)"`** e padrão `VRAM = 6450`.
  - Mantém botões **`Shaders`**, **`Baixar FSR / XeSS / DLSS`** (oficial + SHA-256), **`Mods`**, **`Update`** e **`Enxugar Pipelines`**.

---

## Projetos usados como referência

- **[`ka1qux/clancy-larp`](https://github.com/ka1qux/clancy-larp)** *(base `v2.1.0` FINAL, commit `1409975c` — GPL-3.0-or-later)*
- **`PengVIn`** *(`0.3.1` — referência conceitual)*
- **`victory-bogdy`** *(`V2.6` / `V2.7.0` — `TEX_KEEP_HOT`, `STATIC_ANISO`, `MIP_BIAS` e rede de segurança de `SLAB_REUSE`)*
- **[`larp-more-better`](https://github.com/larp-more-better/larp-more-better)** *(`v0.8.1`)*
- **`skuza-oss/vodka`** *(`v0.9.0`)*

---

## Passo a passo para instalar e jogar (Full)

1. Baixe **`BrejalVI-Beta-v0.3.1-full.zip`** em [**Releases**](https://github.com/BrejalVI/BrejalVI-Beta/releases/latest) e extraia (ex.: `C:\Jogos\BrejalVI-Beta-0.3.1`).
2. Abra **`BrejalVI-Launcher.exe`**.
3. Clique em **Procurar** e selecione a pasta que contém **`game_scarlett_master.exe`**.
4. Na aba **Update**, clique em **`Baixar FSR / XeSS / DLSS`** *(1 clique — baixa oficial com SHA-256)*.
5. Na aba **Gráficos**, use **`fsr4-ultraq`** (recomendado para 8 GB / 16 GB) ou **`Equilibrado`** (`fsr4-85`), com `VRAM = 6450`, `stream = 2200` e **`"Leituras avançadas"` desmarcada**.
6. Na aba **Início**, clique em **`Shaders`** *(prepara o cache e fecha sozinho)* — depois clique em **`▶ JOGAR`**!

**Atalhos:** `F9` painel de desempenho • `F10` menu gráfico com mouse • `Alt+Enter` tela cheia.

> **Dica (16 GB RAM):** feche navegador, Discord e apps pesados antes de jogar para evitar paginação em disco.

---

## Configurações recomendadas na BIOS (Resizable BAR / SAM)

> **Antes:** pressione `Win+R` → `msinfo32` e confira se **`Modo da BIOS`** está em **`UEFI`** (disco em **GPT**).

1. **`Above 4G Decoding`** → **`Enabled`**
2. **`CSM Support`** → **`Disabled`**
3. **`Re-Size BAR Support` / `Smart Access Memory`** → **`Enabled`** *(em placas **Gigabyte**, deixe **`Auto`**)*
4. Salve com **`F10`**.

## Licença

Distribuído sob **GPL-3.0-or-later**, mantendo `LICENSE` e `NOTICE` originais do projeto base **`ka1qux/clancy-larp`**.
