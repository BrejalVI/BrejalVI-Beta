# BrejalVI Beta 0.3

**BrejalVI Beta 0.3** é um fork experimental de camada de compatibilidade para **Windows / D3D12** baseado em **`ka1qux/clancy-larp v2.1.0-test.2`** (`eda515a`, licença **GPL-3.0-or-later**), focado em qualidade de imagem, estabilidade, menor uso de RAM/VRAM e ótima fluidez em placas de **8 GB VRAM** e **16 GB de RAM**.

> **Aviso legal:** este repositório e suas *Releases* **não contêm** arquivos do jogo, saves, caches de shader nem DLLs proprietárias de terceiros. Cada usuário deve fornecer sua própria cópia legal dos arquivos do jogo (`game_scarlett_master.exe`).

---

## Como baixar (Update ou Full)

Acesse [**Releases → `v0.3-beta`**](https://github.com/BrejalVI/BrejalVI-Beta/releases/latest):

- **Já tem a `v0.1-beta` ou `v0.2-beta`?**
  Baixe **`BrejalVI-Beta-v0.3-update.zip`**, extraia dentro da sua pasta antiga e clique em **Substituir os arquivos no destino**. *(Preserva `launcher-settings.ini`, seus saves em `run-data\` e suas DLLs em `bin\`!)*
- **Primeira instalação?**
  Baixe **`BrejalVI-Beta-v0.3-full.zip`**, extraia em uma pasta simples e abra **`BrejalVI-Launcher.exe`**.

---

## Novidades da Beta 0.3
- **Nova base `ka1qux/clancy-larp v2.1.0-test.2`** *(compilada com **`lto = "thin"`** estável — sem os travamentos `AppHangB1` de `Fat-LTO`)*:
  - **`CLANCY_HEAP_KEEP=1`** *(blocos de VRAM guardados por 2 min em placas de 8 GB)*
  - **`CLANCY_TEXTURE_HELPERS`** *(threads extras carregando texturas em paralelo)*
  - **`CLANCY_MIP_CHANGES_APART=1`**, **`CLANCY_PIECES_READ_IN_PLACE=1`**, **`CLANCY_SKIP_TITLE_CLWB=1`**, **`CLANCY_SLOT_VIEWS_SKIP=1`**, **`CLANCY_PIPELINE_ASK_AHEAD=1`** e **`CLANCY_TEXHEAP_COMPACT_MS=1`**
  - Correções para **RX 7600** (`v2.0.1`) e cabos suspensos na **RX 7000** (`v2.1`)
  - **`shader-replace\` atualizado** com os **291** arquivos compilados oficiais da `v2.1.0-test.2`
- **Patches BrejalVI portados para `v2.1`:**
  - **`CLANCY_STATIC_ANISO=wrap+clamp`** e **`CLANCY_AMD_TRILINEAR_ANISO=1`** *(16x AF real em estradas, calçadas, paredes e roupas)*
  - **`CLANCY_MIP_BIAS=-0.23`** no `fsr4-85` *(nitidez matemática exata sem artefatos de mipmap)*
  - **`CLANCY_TEX_KEEP_HOT=1`** *(descarta mips frios antes dos reutilizados)*
  - **`CLANCY_KEEP_WORLD_LOAD=0`** *(reduz `pipes_kept` pela metade em 16 GB RAM)*
  - **`CLANCY_PREPARE_ONLY=1`** *(aquecimento offline pelo botão **`Shaders`**, que fecha sozinho ao salvar)*
  - **Desligados:** `CLANCY_GPU_DETILE`, `CLANCY_SHADER_LICM` e `CLANCY_NATIVE_F16` *(corrige quadros preto e branco e regressões AMD)*
- **`BrejalVI-Launcher.exe` Beta 0.3:**
  - Botão **`Shaders`** na aba **Início** *(compila e salva o cache sem entrar no jogo, fechando sozinho ao terminar)*
  - Botão **`Baixar FSR / XeSS / DLSS`** na aba **Update** *(baixa direto dos repositórios oficiais da **AMD**, **Intel** e **NVIDIA** com verificação **SHA-256**)*
  - Abas **`Mods`**, **`Update`** (varredura automática) e **`Ferramentas`** (**`Enxugar Pipelines`** + `no_keep_drawn=1`)

---

## Projetos usados como referência

- **[`ka1qux/clancy-larp`](https://github.com/ka1qux/clancy-larp)** *(base `v2.1.0-test.2`, commit `eda515a` — GPL-3.0-or-later)*
- **`PengVIn`** *(`0.3.1` — referência conceitual)*
- **`victory-bogdy`** *(`V2.6` / `V2.7.0` — `TEX_KEEP_HOT`, `STATIC_ANISO`, `MIP_BIAS` e rede de segurança de `SLAB_REUSE`)*
- **[`larp-more-better`](https://github.com/larp-more-better/larp-more-better)** *(`v0.8.1`)*
- **`skuza-oss/vodka`** *(`v0.9.0`)*

---

## Passo a passo para instalar e jogar (Full)

1. Baixe **`BrejalVI-Beta-v0.3-full.zip`** em [**Releases**](https://github.com/BrejalVI/BrejalVI-Beta/releases/latest) e extraia (ex.: `C:\Jogos\BrejalVI-Beta-0.3`).
2. Abra **`BrejalVI-Launcher.exe`**.
3. Clique em **Procurar** e selecione a pasta que contém **`game_scarlett_master.exe`**.
4. Na aba **Update**, clique em **`Baixar FSR / XeSS / DLSS`** *(1 clique — baixa oficial com SHA-256)*.
5. Na aba **Gráficos**, clique em **`Equilibrado`** *(recomendado: FSR 4 `0.85x`, nitidez `0.5`, `XeSS FG 2x`, `2200/6800`, `no_keep_drawn=1`)*.
6. Na aba **Início**, clique em **`Shaders`** *(prepara o cache e fecha sozinho)* — depois clique em **`▶ JOGAR`**!

**Atalhos:** `F9` painel de desempenho • `F10` menu gráfico com mouse • `Alt+Enter` tela cheia.

---

## Configurações recomendadas na BIOS (Resizable BAR / SAM)

> **Antes:** pressione `Win+R` → `msinfo32` e confira se **`Modo da BIOS`** está em **`UEFI`** (disco em **GPT**).

1. **`Above 4G Decoding`** → **`Enabled`**
2. **`CSM Support`** → **`Disabled`**
3. **`Re-Size BAR Support` / `Smart Access Memory`** → **`Enabled`** *(em placas **Gigabyte**, deixe **`Auto`**)*
4. Salve com **`F10`**.

## Licença

Distribuído sob **GPL-3.0-or-later**, mantendo `LICENSE` e `NOTICE` originais do projeto base **`ka1qux/clancy-larp`**.
