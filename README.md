# BrejalVI Beta 0.4

**BrejalVI Beta 0.4** é um fork experimental de camada de compatibilidade para **Windows / D3D12** baseado em **`ka1qux/clancy-larp v3.1.0` (`Motor Nativo`)** (`62e977e6`, licença **GPL-3.0-or-later**), focado em **alta fluidez**, **texturas nítidas sem desfoque**, **menor uso de VRAM/RAM em placas de 8 GB / 16 GB** e interface limpa com o **`BrejalVI-Launcher.exe`** (sem links externos de apoio/Discord).

> **Aviso legal:** este repositório e suas *Releases* **não contêm** arquivos do jogo (`game_scarlett_master.exe`, `clancy-game.exe`, `render.pack`), saves, caches de shader nem DLLs proprietárias de terceiros. Cada usuário gera os arquivos nativos localmente a partir da sua própria cópia legal do jogo.

---

## Como baixar (Update ou Full)

Acesse [**Releases → `v0.4-beta`**](https://github.com/BrejalVI/BrejalVI-Beta/releases/latest):

- **Já tem a `v0.1-beta`, `v0.2-beta`, `v0.3-beta` ou `v0.3.1-beta`?**
  Baixe **`BrejalVI-Beta-v0.4-update.zip`**, extraia dentro da sua pasta antiga e clique em **Substituir os arquivos no destino**. *(Preserva seus saves em `data\` / `run-data\` e DLLs em `bin\`!)*
- **Primeira instalação?**
  Baixe **`BrejalVI-Beta-v0.4-full.zip`**, extraia em uma pasta simples e abra **`BrejalVI-Launcher.exe`**.

---

## Novidades da Beta 0.4
- **Novo `Motor Nativo` (`ka1qux/clancy-larp v3.1.0`, `lto = "thin"` estável):**
  - Roda o jogo direto em **Windows / D3D12 nativo**, com enorme ganho de FPS e estabilidade!
  - **Resultado real medido (2h20m contínuos / `226.234` frames, RX 7600 8 GB, 16 GB RAM):**
    - **FPS base:** **`26,9 avg / 29,0 p50 / 30,3 max`** (~**`54–58 FPS`** mostrados com `XeSS FG 2x`!)
    - **`p10` FPS:** **`20,0`**
    - **Crashes / panics:** **`0`** em 2h20m!
    - **Texturas residentes:** **`32.095` texturas (`1.029–1.120 MiB`)**, apenas `25–31 MiB` desperdiçados (vs `~865 MiB` antes na `v2.1`!)
  - Correções AMD para **pele, tatuagens, sujeira nos personagens, luzes à noite e sombras de postes/lâmpadas**.
  - Envia o primeiro mip de cada textura **antes** das versões mais nítidas de texturas já visíveis.
- **Rebrand completo `BrejalVI Beta v0.4`:**
  - Overlays `F9` (pequeno, médio e cartão), menu `F10`, telas de preparo/carregamento, conquistas, estúdio, `mouse` e traduções `pt-BR`/`en`.
  - Compilado **sem caminhos locais embutidos** (`0` vazamentos).
- **`BrejalVI-Launcher.exe` Beta 0.4 (visual clássico + suporte completo ao Motor Nativo):**
  - **Sem `Clancy Launcher.exe`**, sem botões de **Apoio / Discord / Ko-Fi / Pix**, com **logo e ícone próprios** na janela, barra de tarefas e executável.
  - Seletor **`Motor: Nativo v3.1.0 (D3D12 direto) / Normal`**, **`HDR10`**, **`V-Sync`**, **`Menus 60 FPS`**, **`Frame Warp`**, **`Anti-Lag 2 (AMD)`**.
  - Config padrão estável para 8 GB VRAM: **`Series S`**, **`FSR 4 Quality` (`0.667`)**, **`XeSS FG 2x`**, **`AF 16x`**, **`VRAM = Automático (6800 MB)`**, **`Stream = 2200 MB`**, **`HDR off`** e **sem `CLANCY_RRB=1` forçado** *(evita despejo precoce de texturas na RAM do PC em placas sem Resizable BAR; usa o alívio automático nativo do `v3.1.0`)*.
  - Lê métricas direto do `logs\native.log`, prepara o Motor Nativo via `clancy-native.exe setup`/`compile` e mantém **`Baixar FSR / XeSS / DLSS`** (oficial + SHA-256), **`Mods`** e **`Update`**.
  - **Fix de estabilidade (`v0.4`):** removido `CLANCY_RRB=1` forçado e ajuste de `CLANCY_CARD_BUDGET_MB` (só envia valores exatos suportados pelo motor `4096/6144/8192...`; valores intermediários como `6800` deixam o limite real do Windows) — validado em missão completa de **1 hora contínua** sem travamentos.

---

## Projetos usados como referência

- **[`ka1qux/clancy-larp`](https://github.com/ka1qux/clancy-larp)** *(base `v3.1.0`, commit `62e977e6` — GPL-3.0-or-later)*
- **`PengVIn`** *(`0.3.1` — referência conceitual)*
- **`victory-bogdy`** *(`V2.6` / `V2.7.0`)*
- **[`larp-more-better`](https://github.com/larp-more-better/larp-more-better)** *(`v0.8.1`)*
- **`skuza-oss/vodka`** *(`v0.9.0`)*

---

## Passo a passo para instalar e jogar (Full)

1. Baixe **`BrejalVI-Beta-v0.4-full.zip`** em [**Releases**](https://github.com/BrejalVI/BrejalVI-Beta/releases/latest) e extraia (ex.: `C:\Jogos\BrejalVI-Beta-0.4`).
2. Abra **`BrejalVI-Launcher.exe`**.
3. Clique em **Procurar** e aponte para a pasta que contém **`game_scarlett_master.exe`**.
4. Na aba **Update**, clique em **`Baixar FSR / XeSS / DLSS`** *(1 clique — baixa oficial com SHA-256)*.
5. Na aba **Gráficos**, confira **`Motor: Nativo v3.1.0`**, **`Series S`**, **`FSR 4 Quality`**, **`XeSS FG 2x`**, **`AF 16x`**, **`VRAM 6800` (automático)**, **`Stream 2200`** e **`HDR` desmarcado**.
6. Na aba **Início**, clique em **`▶ JOGAR`**!
   - *Na 1ª vez no Motor Nativo, o `clancy-native.exe` gera os arquivos nativos a partir do seu jogo (~10–15 min uma única vez). Depois abre em segundos!*

**Atalhos:** `F9` painel de desempenho • `F10` menu gráfico com mouse • `Alt+Enter` tela cheia.

---

## Configurações recomendadas na BIOS (Resizable BAR / SAM)

> **Antes:** pressione `Win+R` → `msinfo32` e confira se **`Modo da BIOS`** está em **`UEFI`** (disco em **GPT**).

1. **`Above 4G Decoding`** → **`Enabled`**
2. **`CSM Support`** → **`Disabled`**
3. **`Re-Size BAR Support` / `Smart Access Memory`** → **`Enabled`** *(em placas **Gigabyte**, deixe **`Auto`**)*
4. Salve com **`F10`**.

## Licença

Distribuído sob **GPL-3.0-or-later**, mantendo `LICENSE`, `NOTICE`, `bin\native\NOTICE.md` e `bin\native\THIRD-PARTY-NOTICES.md` originais do projeto base **`ka1qux/clancy-larp`**.
