# BrejalVI Beta 0.7.3

**BrejalVI Beta 0.7.3** é um fork experimental de camada de compatibilidade para **Windows / D3D12** baseado em **`ka1qux/clancy-larp v3.1.18` (`Motor Nativo` e `Modo Normal`)** (`11a2ac68`, licença **GPL-3.0-or-later**), otimizado especialmente para **GPUs AMD de 8 GB VRAM e PCs com 16 GB RAM**, com foco em **alta fluidez (`~73 FPS` média com `Intel XeSS FG 2x + XeLL`)**, **resolução interna `0.72x` (`1384×776`) em `FSR 4.1.2 INT8`**, **Pack Series X Leve**, **verificador real de compatibilidade de mods (PE x64 + dependências + log)** e **0 avisos falsos de VRAM cheia / 0 crashes em sessões longas**.

> **Aviso legal:** este repositório e suas *Releases* **não contêm** arquivos do jogo (`game_scarlett_master.exe`, `clancy-game.exe`, `render.pack`), saves, caches de shader nem DLLs proprietárias de terceiros. Cada usuário gera os arquivos nativos localmente a partir da sua própria cópia legal do jogo.

---

## Como baixar (Update ou Full)

Acesse [**Releases → `v0.7.3-beta`**](https://github.com/BrejalVI/BrejalVI-Beta/releases/latest):

- **Já tem a `v0.7.2-beta`, `v0.7.1-beta`, `v0.7-beta` ou anterior?**
  Baixe **`BrejalVI-Beta-v0.7.3-update.zip`**, extraia dentro da sua pasta antiga e clique em **Substituir os arquivos no destino**. *(Inclui `bin\D3D12\` e preserva seus saves em `data\` / `run-data\`, seus mods em `mods\`, seu `launcher-settings.ini` e suas DLLs de FSR/XeSS/DLSS!)*
  - *Dica ao atualizar:* abra o launcher, vá em **Gráficos** e clique em **`8 GB Campeão`** para aplicar o novo perfil **`v0.7.3`** (`FSR 4 0.72x INT8` + `XeSS FG 2x` + `Pack Series X Leve`).
- **Primeira instalação?**
  Baixe **`BrejalVI-Beta-v0.7.3-full.zip`**, extraia em uma pasta simples e abra **`BrejalVI-Launcher.exe`**.

---

## Novidades da Beta 0.7.3

### 1. Novos patches Rust na `clancy_native.dll` (gestão real de VRAM para 8 GB / 16 GB RAM)
- **Reciclagem destravada de *render targets* ociosos em PCs de 16 GB RAM (`render/limit.rs` + `render/textures.rs`):**
  - Adicionado `ordinary_has_for_sleep(bytes)` com reserva de **1 GiB de RAM física + 2 GiB de commit** para `asleep.rs` (antes exigia 2 GiB de RAM física livre, bloqueando a limpeza **136×** por sessão em PCs de 16 GB).
  - Em teste real de 22 min, reduziu bloqueios de **`136 → 0`** e reciclou **`1.260 MiB`** de alvos antigos da VRAM com **`0 MiB` de eviction do Windows (`p50`/`p95`)**!
- **Fim do borramento preso e do aviso falso `"A placa de vídeo está cheia"` (`engine/texture_relief.rs`):**
  - Calibrado para 8 GB: só atua quando a VRAM realmente aperta (`OVER_AT = -256 MiB`, `< ~450 MiB` livres reais por `WAITS = 10 s`), ignorando picos curtos de carregamento.
  - Recuperação rápida assim que a VRAM volta ao normal (`ROOM = 0`, `≥ ~710 MiB` livres por `RESTS = 10 s`, mantendo 256 MiB de histerese anti-oscilação) — **0 avisos vermelhos de VRAM cheia** em 22 min de jogo!
- Mantidos todos os patches da `v0.7` sobre **`ka1qux/clancy-larp v3.1.18`** (`11a2ac68`, `lto = "thin"`): escala customizada `0.72x` (`1384×776`), compactação RT (`rays_packed`), fios inteiros e shaders leves na RX 7000, `CLANCY_HOST_CACHE=512`, `CLANCY_SERIES_S_POOL=0`, `CLANCY_NATIVE_RENDER_GPU_UPLOAD=0` e `CLANCY_STREAM_BUDGET_MB=2200`.

### 2. Perfil **`8 GB Campeão`** com **Pack Series X Leve** (qualidade de Series X no orçamento de memória do Series S)
- Mantém o esqueleto de memória seguro do **`Series S`** (`stream_mb = 2200`, `host_cache = 512`), elevando seletivamente os efeitos visuais de alto impacto e baixo custo de VRAM do **Series X**:
  - `lighting_quality = high`, `subsurface_scatter_quality = high`, `pom_quality = high`, `alpha_transmission = high`, `decal_quality = high`
  - `directional_shadow_quality = high`, `shadow_soft_shadows = high`, `shadow_alpha_shadow_quality = medium`, `ssro_sample_count = 2`
  - `tree_quality = medium`, `object_detail_distance = 1`, `reflection_quality = medium`, `volumetrics_quality = default` *(elimina blocos de neblina em interiores)*
  - `water_lighting_quality = high`, `water_surface_wave_sim_quality = high`, `map_msaa = on`
  - `upscaler_sharpening = 0.9`, `color_clarity = 0.2`, `color_contrast = 1.1`, `color_saturation = 1.1`, `motion_blur = off` *(valores válidos em passos de `0.1`, sem avisos ignorados no log)*
- Limpeza do aviso de `upscaler_mode = 0.72` no `settings.ini` (`upscaler_mode = quality` no INI enquanto `CLANCY_UPSCALER_SCALE=0.72` aplica `1384×776` limpo).

### 3. `BrejalVI-Launcher.exe` Beta 0.7.3 (Verificador de Compatibilidade de Mods + `Modo Boost` com `slu.exe quit`)
- **Verificador real de Compatibilidade de Mods na aba `Mods`:**
  - Nova coluna **`Compatibilidade (Motor)`**, botão **`Verificar Mods`** com relatório completo e alerta automático ao instalar novos mods.
  - Inspeciona cabeçalhos PE reais (**x64 vs 32-bit vs arquivo corrompido**) e tabelas de **Imports / Delay-Load Imports** (detecta dependência de `ViceHook.dll`, VC++ x64, DLLs ausentes, proxies gráficos como `dxgi.dll`/`version.dll` na pasta errada, `vise_core.dll` solto fora de `mods\vise\`, subpastas ausentes e duplicatas sombreadas).
  - Lê `logs\native.log` / `logs\play.log` da última execução e exibe o status real de carregamento (`mod loaded`, `mod left to its plugin host`, `Erro 126`, etc.).
- **Correção definitiva do `Seelen UI` no `Modo Boost`:**
  - Agora encerra o **Seelen UI** via comando oficial **`slu.exe quit`** (em vez de `taskkill /F`, que fazia o serviço `slu-service.exe` reabrir o Seelen 1 segundo depois!), liberando de fato **`~1 GB` de VRAM (`msedgewebview2` + DWM)** e **`~1,5 GB` de RAM** durante toda a partida, e reabre o Seelen UI automaticamente ao fechar o jogo.
- Mantém o **instalador inteligente de `.zip` completos** (`v0.7.2`), correção do **erro código `3`** ao atualizar o Motor Nativo (`v0.7.1`) e botão **"Faça sua doação"** (`https://tipa.ai/BrejalVI`).

### 4. Resultados reais validados (`RX 7600 8 GB / Ryzen 7 3800X / 16 GB RAM`)
| Teste | Resolução interna | FPS mostrados (`XeSS FG 2x`) | GPU / frame | VRAM média / Orçamento | Eviction / Avisos |
| --- | --- | ---: | ---: | ---: | --- |
| **Beta 0.7.3 (`22 min`, `49.998` frames, Pack Series X Leve)** | `0.72x` (`1384×776`) | **`73,2` média (`p50 = 74`, `p95 = 88`, máx `94`)** | **`27,4 ms`** *(CPU `10–12 ms`)* | **`6.339 / 7.106 MiB`** | **`0 MiB` (`p95`) • `0` avisos VRAM • `0` crashes** |
| **Sessão longa `1h29m` (`v3.1.17`)** | `0.72x` (`1384×776`) | **`70,8` média (`p50 = 72`, máx `100`)** | `21,5 ms` | `6.460 MiB` | `0` crashes (`206.734` frames) |

---

## Projetos usados como referência

- **[`ka1qux/clancy-larp`](https://github.com/ka1qux/clancy-larp)** *(base `v3.1.18`, commit `11a2ac68` — GPL-3.0-or-later)*
- **`PengVIn`** *(`0.3.1` — referência conceitual)*
- **`victory-bogdy`** *(`V2.6` / `V2.7.0`)*
- **[`larp-more-better`](https://github.com/larp-more-better/larp-more-better)** *(`v0.8.1`)*
- **`skuza-oss/vodka`** *(`v0.9.0`)*

---

## Passo a passo para instalar e jogar (Full)

1. Baixe **`BrejalVI-Beta-v0.7.3-full.zip`** em [**Releases**](https://github.com/BrejalVI/BrejalVI-Beta/releases/latest) e extraia (ex.: `C:\Jogos\BrejalVI-Beta-0.7.3`).
2. Abra **`BrejalVI-Launcher.exe`**.
3. Clique em **Procurar** e aponte para a pasta que contém **`game_scarlett_master.exe`**.
4. Na aba **Update**, clique em **`Baixar FSR / XeSS / DLSS`** *(1 clique — download oficial verificado com SHA-256)*.
5. Na aba **Gráficos**, clique em **`8 GB Campeão`** *(aplica `Motor Nativo v3.1.18`, `Series S`, `FSR 4 — Quality+ (0.72x)`, `Intel XeSS FG 2x + XeLL`, `FPS 60`, `AF 16x`, `Stream 2200`, `Cache 512 MB`, `Modo Boost` marcado e `Pack Series X Leve`)*.
6. Na aba **Início**, clique em **`▶ JOGAR`**!
   - *Na 1ª vez no Motor Nativo (ou ao atualizar de versões anteriores para `v3.1.18`), o `clancy-native.exe` prepara/atualiza os arquivos nativos localmente. Depois abre em segundos!*

**Atalhos:** `F9` painel de desempenho • `F10` menu gráfico com mouse • `Alt+Enter` tela cheia.

---

## Configurações recomendadas na BIOS (XMP + Resizable BAR / SAM)

> **Antes:** pressione `Win+R` → `msinfo32` e confira se **`Modo da BIOS`** está em **`UEFI`** (disco em **GPT**).

1. **Memória RAM (`XMP` / `DOCP` / `EXPO`)** → **`Profile 1`** *(ex.: 3200 MT/s — evita rodar travado em 2666 MT/s e melhora bastante os 1% lows e streaming em CPUs Ryzen)*
2. **`Above 4G Decoding`** → **`Enabled`**
3. **`CSM Support`** → **`Disabled`**
4. **`Re-Size BAR Support` / `Smart Access Memory`** → **`Enabled`** *(em placas **Gigabyte**, deixe **`Auto`**)*
5. Salve com **`F10`**.

## Apoie o projeto

Deixe sua ajuda pelo trabalho de otimizar: https://tipa.ai/BrejalVI

## Licença

Distribuído sob **GPL-3.0-or-later**, mantendo `LICENSE`, `NOTICE`, `bin\native\NOTICE.md` e `bin\native\THIRD-PARTY-NOTICES.md` originais do projeto base **`ka1qux/clancy-larp`**.
