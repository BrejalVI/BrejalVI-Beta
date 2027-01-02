# BrejalVI Beta 0.7.2

**BrejalVI Beta 0.7.2** é um fork experimental de camada de compatibilidade para **Windows / D3D12** baseado em **`ka1qux/clancy-larp v3.1.18` (`Motor Nativo` e `Modo Normal`)** (`11a2ac68`, licença **GPL-3.0-or-later**), otimizado especialmente para **GPUs AMD de 8 GB VRAM e PCs com 16 GB RAM**, com foco em **alta fluidez (`64–72 FPS` com `Intel XeSS FG 2x + XeLL`)**, **resolução interna `0.72x` (`1384×776`) em `FSR 4.1.2 INT8`**, **nitidez reforçada (`Clarity` + `LOD Bias Auto suave`)** e **0 crashes em sessões longas**.

> **Aviso legal:** este repositório e suas *Releases* **não contêm** arquivos do jogo (`game_scarlett_master.exe`, `clancy-game.exe`, `render.pack`), saves, caches de shader nem DLLs proprietárias de terceiros. Cada usuário gera os arquivos nativos localmente a partir da sua própria cópia legal do jogo.

---

## Como baixar (Update ou Full)

Acesse [**Releases → `v0.7.2-beta`**](https://github.com/BrejalVI/BrejalVI-Beta/releases/latest):

- **Já tem a `v0.7.1-beta`, `v0.7-beta`, `v0.6-beta` ou anterior?**
  Baixe **`BrejalVI-Beta-v0.7.2-update.zip`**, extraia dentro da sua pasta antiga e clique em **Substituir os arquivos no destino**. *(Inclui `bin\D3D12\` para evitar erro código 3 em upgrades antigos e preserva seus saves em `data\` / `run-data\`, seus mods em `mods\`, seu `launcher-settings.ini` e suas DLLs de FSR/XeSS/DLSS!)*
  - *Dica ao atualizar:* abra o launcher, vá em **Gráficos** e clique em **`8 GB Campeão`** para aplicar o novo perfil **`v0.7`** (`FSR 4 0.72x INT8` + `XeSS FG 2x` + `Clarity 0.2` + `Reflexos Medium`). Na 1ª execução na `v3.1.18`, o preparo nativo atualiza os novos shaders leves da RX 7000 automaticamente.
- **Primeira instalação?**
  Baixe **`BrejalVI-Beta-v0.7.2-full.zip`**, extraia em uma pasta simples e abra **`BrejalVI-Launcher.exe`**.

---

## Novidades da Beta 0.7

### 1. Base atualizada de `v3.1.11` → `ka1qux/clancy-larp v3.1.18` (`11a2ac68`, `lto = "thin"`)
Salto de **7 versões upstream** com foco direto em **AMD RX 6000/7000 (8 GB) e PCs com 16 GB RAM**:
- **Compactação de estruturas RT (`v3.1.12`, `rays_packed`):** reduz drasticamente a VRAM ocupada pelas estruturas de Ray Tracing (até **`-1,26 GB`** economizados em sessão real!).
- **Correções específicas para RX 7000 (`v3.1.13` / `v3.1.17` / `v3.1.18`):** para de descartar pixels em shaders interrompidos, **shaders mais leves em RX 6000/7000** e **fios de energia 100% inteiros na RX 7000**.
- **Estabilidade de FPS em VRAM cheia (`v3.1.14` / `v3.1.15`):** placas Radeon mantêm o FPS estável quando a memória aperta.
- **Menos micro-stutters em `16 GB` de RAM (`v3.1.16`).**
- **Correções de estabilidade e qualidade (`v3.1.18`):** fim da luz piscando em prateleiras/lojas (`drawn_beside.rs`), **`3` crashes a menos** (`wheel_contacts.rs` / `title_faults.rs`), feedback de gatilhos e limite de FPS em segundo plano.

### 2. Novos patches BrejalVI em código Rust (nitidez + gestão de VRAM para 8 GB)
- **Escala intermediária customizada no upscaler (`settings/mod.rs`):** `CLANCY_UPSCALER_SCALE` e `upscaler_mode` agora aceitam qualquer fator entre `0.333` e `1.0` — habilitando **`0.72x` (`1384×776`)**, que entrega **`+17%` mais pixels reais** que `Quality` (`0.667x`) sem o estouro de VRAM do `Ultra Quality` (`0.77x`).
- **Recuperação preventiva de *render targets* ociosos (`card.rs` + `asleep.rs`):** em placas de 8 GB, começa a mover alvos mortos da VRAM para RAM quando sobra `< 1 GiB` (`card::tight()`, varredura `QUIET = 120`), antes de encostar no teto.
- **Recuperação mais rápida das texturas distantes (`texture_relief.rs`):** ignora picos rápidos de carregamento (`WAITS = 6 s`) e recupera a nitidez das texturas ao longe bem mais rápido quando a VRAM folga (`ROOM = 320 MiB`, `RESTS = 25 s`).
- Mantido **`CLANCY_HOST_CACHE=512`** (`rows.rs`), **`CLANCY_SERIES_S_POOL=0`**, **`CLANCY_NATIVE_RENDER_GPU_UPLOAD=0`** e **`CLANCY_STREAM_BUDGET_MB=2200`**.

### 3. Melhoria visual sem perder fluidez (perfil **`8 GB Campeão`** v0.7)
- **`FSR 4.1.2 INT8` em `0.72x` (`1384×776`)** + **`Intel XeSS FG 2x + XeLL`** (`frame_rate = 60`, sem recorte branco sob carros).
- **Filtro nativo de pós-processamento (`< 0,2 ms`, `0 MB` VRAM):** `color_clarity = 0.2`, `color_contrast = 1.05`, `color_saturation = 1.05` (mais relevo e profundidade em asfalto, paredes, vegetação e rostos, aplicado também nos quadros gerados!).
- **`reflection_quality = medium`** + **`mip_bias = auto-soft`** + **`water_filter = 1`** combinados ao streaming leve para 8 GB / 16 GB (`texture_distance_all = 0.75`, `object_detail_distance = 0.75`, `draw_distance = 90%`, `car_detail_distance = 75%`, `crowd/traffic = 50%`, `mirror/GI/volumetrics/deepsurface/bvh = low`).

### 4. Resultados reais validados (`RX 7600 8 GB / Ryzen 7 3800X / 16 GB RAM`)
| Teste | Resolução interna | FPS mostrados (`XeSS FG 2x`) | GPU / frame | VRAM média | Estabilidade |
| --- | --- | ---: | ---: | ---: | --- |
| **Sessão longa `1h29m` (`v3.1.17`)** | `0.72x` (`1384×776`) | **`70,8` média (`p50 = 72`, máx `100`)** | `21,5 ms` | `6.460 MiB` | `0` crashes (`206.734` frames) |
| **Perfil final `v3.1.18` (+ `Clarity 0.2` + `Reflexos Med`)** | `0.72x` (`1384×776`) | **`64,4` média (`p50 = 66`, máx `72`)** | **`25,9 ms`** (`máx 29,0`) | **`5.997 MiB`** (`568/569 MiB` texturas) | `0` crashes / `0` panics |

### 5. `BrejalVI-Launcher.exe` Beta 0.7.2 (Gerenciador de Mods completo + correção do erro código `3`)
- **Novo Gerenciador de Mods na aba `Mods` (`v0.7.2`):**
  - **Extração inteligente de `.zip` completos:** ao clicar em **`+ Adicionar Mod`** com um `.zip`, agora extrai também subpastas, `.ini`, `.toml`, `.json`, temas, idiomas e DLLs auxiliares — detectando automaticamente pacotes com pasta `mods/` ou wrapper de release (sem criar `mods\mods\`), preservando `vise\vise_core.dll` e bloqueando caminhos inválidos (*Zip Slip*).
  - **Pasta unificada `mods\`:** instala e abre a pasta `mods\` na raiz do BrejalVI (lida em 1º lugar no Motor Nativo e no Modo Normal, intacta após updates em `bin\`).
  - **Listagem unificada das 4 pastas oficiais:** mostra mods de `mods\`, `bin\mods\`, `bin\native\mods\` e `AppData\clancy\mods\`, incluindo **`vise\vise_core.dll`**.
  - **Duplo clique** ativa/desativa o mod rapidamente; ao **Remover**, pergunta também se deseja apagar a pasta de dados homônima (ex.: `Kerosene\`, `vicex\`, `vise\`).
- **Correção definitiva do erro código `3` ao atualizar o Motor Nativo:**
  - `bin\D3D12\D3D12Core.dll` agora acompanha **tanto o `full.zip` quanto o `update.zip`** e o launcher também copia automaticamente de pastas antigas (`D3D12\`, `bin\native\D3D12\`, `<jogo>\clancy\bin\D3D12\`).
  - Limpa automaticamente `prepare-stop` órfão, passa `compile ... alone` + `CLANCY_LOG_FILE`, exibe o **progresso em `%` ao vivo** no rodapé, grava `logs\native-setup.log` e mostra uma janela clara em português com o motivo exato se houver qualquer impedimento (`< 3 GB` livres em disco, pasta errada, jogo aberto em segundo plano, etc.).
- Atualizado para **`Motor Nativo v3.1.18`** (e `brejalvi.exe` Modo Normal também compilado na `v3.1.18`).
- Nova opção **`FSR 4 — Quality+ (0.72x / 1376×784)`** na aba **Gráficos** e novo perfil **`8 GB Campeão`** embutido.
- **`Modo Boost` ampliado:** agora encerra e reabre automaticamente também o **`Seelen UI`** (`seelen-ui.exe` + processos filhos `msedgewebview2`, liberando até **`~980 MB`** de VRAM!), além de navegadores, Discord, Spotify, Epic, OBS, Steam (`-shutdown`) e janela do Adrenalin.
- Botão **"Faça sua doação"** na aba **Início** para apoiar o trabalho de otimização: https://tipa.ai/BrejalVI
- **`0` vazamentos de caminhos locais** em todos os binários e código-fonte.

---

## Projetos usados como referência

- **[`ka1qux/clancy-larp`](https://github.com/ka1qux/clancy-larp)** *(base `v3.1.18`, commit `11a2ac68` — GPL-3.0-or-later)*
- **`PengVIn`** *(`0.3.1` — referência conceitual)*
- **`victory-bogdy`** *(`V2.6` / `V2.7.0`)*
- **[`larp-more-better`](https://github.com/larp-more-better/larp-more-better)** *(`v0.8.1`)*
- **`skuza-oss/vodka`** *(`v0.9.0`)*

---

## Passo a passo para instalar e jogar (Full)

1. Baixe **`BrejalVI-Beta-v0.7.2-full.zip`** em [**Releases**](https://github.com/BrejalVI/BrejalVI-Beta/releases/latest) e extraia (ex.: `C:\Jogos\BrejalVI-Beta-0.7.2`).
2. Abra **`BrejalVI-Launcher.exe`**.
3. Clique em **Procurar** e aponte para a pasta que contém **`game_scarlett_master.exe`**.
4. Na aba **Update**, clique em **`Baixar FSR / XeSS / DLSS`** *(1 clique — download oficial verificado com SHA-256)*.
5. Na aba **Gráficos**, confira **`Motor: Nativo v3.1.18`**, **`Series S`**, **`FSR 4 — Quality+ (0.72x)`**, **`Intel XeSS FG 2x + XeLL`**, **`FPS 60`**, **`AF 16x`**, **`VRAM 6800` (automático)**, **`Stream 2200`**, **`Cache 512 MB`**, **`Modo Boost` marcado** e **`HDR` / `Anti-Lag 2` desmarcados** *(ou clique no botão **`8 GB Campeão`**)*.
6. Na aba **Início**, clique em **`▶ JOGAR`**!
   - *Na 1ª vez no Motor Nativo (ou ao atualizar de versões anteriores para `v3.1.18`), o `clancy-native.exe` prepara/atualiza os arquivos nativos localmente. Depois abre em segundos!*

**Atalhos:** `F9` painel de desempenho • `F10` menu gráfico com mouse • `Alt+Enter` tela cheia.

---

## Configurações recomendadas na BIOS (Resizable BAR / SAM)

> **Antes:** pressione `Win+R` → `msinfo32` e confira se **`Modo da BIOS`** está em **`UEFI`** (disco em **GPT**).

1. **`Above 4G Decoding`** → **`Enabled`**
2. **`CSM Support`** → **`Disabled`**
3. **`Re-Size BAR Support` / `Smart Access Memory`** → **`Enabled`** *(em placas **Gigabyte**, deixe **`Auto`**)*
4. Salve com **`F10`**.

## Apoie o projeto

Deixe sua ajuda pelo trabalho de otimizar: https://tipa.ai/BrejalVI

## Licença

Distribuído sob **GPL-3.0-or-later**, mantendo `LICENSE`, `NOTICE`, `bin\native\NOTICE.md` e `bin\native\THIRD-PARTY-NOTICES.md` originais do projeto base **`ka1qux/clancy-larp`**.
