# BrejalVI Beta 0.5

**BrejalVI Beta 0.5** é um fork experimental de camada de compatibilidade para **Windows / D3D12** baseado em **`ka1qux/clancy-larp v3.1.3` (`Motor Nativo`)** (`a835f044`, licença **GPL-3.0-or-later**), otimizado especialmente para **GPUs de 8 GB VRAM e PCs com 16 GB RAM**, com foco em **fluidez estável (~54–60 FPS com FSR 3.1 FG 2x)**, **texturas nítidas sem desfoque**, **0 travamentos em sessões longas** e interface limpa no **`BrejalVI-Launcher.exe`**.

> **Aviso legal:** este repositório e suas *Releases* **não contêm** arquivos do jogo (`game_scarlett_master.exe`, `clancy-game.exe`, `render.pack`), saves, caches de shader nem DLLs proprietárias de terceiros. Cada usuário gera os arquivos nativos localmente a partir da sua própria cópia legal do jogo.

---

## Como baixar (Update ou Full)

Acesse [**Releases → `v0.5-beta`**](https://github.com/BrejalVI/BrejalVI-Beta/releases/latest):

- **Já tem a `v0.4-beta` (ou anterior)?**
  Baixe **`BrejalVI-Beta-v0.5-update.zip`**, extraia dentro da sua pasta antiga e clique em **Substituir os arquivos no destino**. *(Preserva seus saves em `data\` / `run-data\`, seu `launcher-settings.ini` e suas DLLs em `bin\`!)*
  - *Dica ao atualizar da `v0.4`:* abra o launcher, vá em **Gráficos** e clique em **`8 GB Campeão`** para aplicar o novo perfil otimizado (`GI Low` + `FSR 3.1 FG 2x`) no seu `settings.ini`.
- **Primeira instalação?**
  Baixe **`BrejalVI-Beta-v0.5-full.zip`**, extraia em uma pasta simples e abra **`BrejalVI-Launcher.exe`**.

---

## Novidades da Beta 0.5

### 1. Base atualizada para `ka1qux/clancy-larp v3.1.3` + Patches BrejalVI de Memória 8 GB
- **Base `v3.1.3` (`a835f044`, `lto = "thin"` estável):** todas as correções upstream de streaming, texturas, RT e estabilidade.
- **Patch BrejalVI de Reclaim de Residência (`files_card.rs`, `strayed.rs`, `carry.rs`, `mapper.rs`, `space.rs`, `rays.rs`, `hooks.rs`):**
  - Corrige trava do `Back::Over` em `files_card.rs` que podia bloquear permanentemente reclaims futuros de VRAM.
  - Inclui **heaps de espaço (`space`) e pool de raios (`rays.pool`)** no reclaim seguro de residência (`MakeResident` sincronizado sem deadlocks), recuperando até **`4.054 MiB`** em `< 40 ms` sem panics nem TDR.
  - Limiares ajustados (`OUTSIDE = 64 MiB`, `ROOM = 256 MiB`, `STEADY = 6 s`, cooldown de `60 s`).
- **Ajustes nativos automáticos para 8 GB VRAM / 16 GB RAM no Launcher:**
  - `CLANCY_SERIES_S_POOL=0` (**`-922 MiB` VRAM** preservados frente ao pool expandido da `v3.1.3`).
  - `CLANCY_NATIVE_RENDER_GPU_UPLOAD=0` (**`-1,3 GB` VRAM** economizados em placas de 8 GB).
  - `CLANCY_HOST_CACHE=512` (reduz uso de RAM compartilhada em ~2,4 GB em PCs de 16 GB).
  - `CLANCY_STREAM_BUDGET_MB=2200` (mantém ~2 GB de RAM física livres sem paginação pesada).
  - Limpeza automática de chaves antigas (`rrb` / `stream_budget`) em `menu_style.ini`.

### 2. Perfil **`8 GB Campeão`** embutido (validado em 1h35m contínuos!)
- **Resultado real medido (RX 7600 8 GB / Ryzen 7 3800X / 16 GB RAM / Windows 11 24H2 com SAM ativo):**
  - **Sessão contínua:** **`1h34m37s`** (`152.734` frames) — **`0` crashes, `0` panics, `0` TDRs, `0` frames descartados pela GPU!**
  - **Gameplay ativo após `global_illumination_quality = low` + `FSR 3.1 FG 2x`:**
    - **FPS mostrados (FSR 3.1 FG 2x):** **`54,2 FPS` média** (`p50 = 57 FPS`, `p10 = 45 FPS`, `máx = 63 FPS`)
    - **FPS base nativo:** **`27,3–29,1 FPS` média** (`p50 = 28,7–30,0 FPS`), com `< 20 FPS` caindo de **40,3%** para apenas **0,6%**!
    - **VRAM média:** **`6.757 MiB`**, com **`0` eventos de reclaim de emergência** nos últimos **71 minutos seguidos**!
- **Descoberta-chave da `v0.5`:** em placas AMD RDNA 3 de 8 GB, **`global_illumination_quality = low`** libera **`~670 MiB` de VRAM** e elimina o gargalo de 40x no shader `CS_ScreenProbes_ActivateRays` em estacionamentos/áreas densas — mantendo **`ray_tracing = hardware`**, interiores bem iluminados, **sombras limpas** (`shadow_soft_shadows = default`, `shadow_alpha_shadow_quality = default`) e **zero objetos piscando** (`small_cull_threshold = default`).
- **Frame Generation padrão alterado para `AMD FSR 3.1 FG 2x`:** usa apenas **`104 MB` de VRAM** (vs `213 MB` do `XeSS FG` = **`-109 MB` de VRAM livres**).

### 3. `BrejalVI-Launcher.exe` Beta 0.5
- **Novo `Modo Boost`:** fecha automaticamente navegadores, Discord, Spotify, Epic, OBS, **Steam** (via `steam.exe -shutdown`) e a janela do **Adrenalin** antes de iniciar o jogo — e reabre automaticamente ao fechar o jogo *(exceto o Adrenalin)*.
- **Novo seletor `Cache RAM→VRAM`** (`512 MB` padrão ideal para 16 GB RAM).
- **Novo botão de perfil rápido `8 GB Campeão`** na aba **Gráficos** (e geração automática do perfil 8 GB no primeiro arranque se `settings.ini` ainda não existir).
- Botões da aba **Ferramentas** (`Logs`, `Saves`, `settings.ini`) apontam automaticamente para as pastas do Motor Nativo (`logs\`, `data\7952987A\`).
- **Sem `Clancy Launcher.exe`**, sem links de apoio/Discord/Ko-Fi/Pix, com logo e ícone próprios e **`0` vazamentos de caminho local**.

---

## Projetos usados como referência

- **[`ka1qux/clancy-larp`](https://github.com/ka1qux/clancy-larp)** *(base `v3.1.3`, commit `a835f044` — GPL-3.0-or-later)*
- **`PengVIn`** *(`0.3.1` — referência conceitual)*
- **`victory-bogdy`** *(`V2.6` / `V2.7.0`)*
- **[`larp-more-better`](https://github.com/larp-more-better/larp-more-better)** *(`v0.8.1`)*
- **`skuza-oss/vodka`** *(`v0.9.0`)*

---

## Passo a passo para instalar e jogar (Full)

1. Baixe **`BrejalVI-Beta-v0.5-full.zip`** em [**Releases**](https://github.com/BrejalVI/BrejalVI-Beta/releases/latest) e extraia (ex.: `C:\Jogos\BrejalVI-Beta-0.5`).
2. Abra **`BrejalVI-Launcher.exe`**.
3. Clique em **Procurar** e aponte para a pasta que contém **`game_scarlett_master.exe`**.
4. Na aba **Update**, clique em **`Baixar FSR / XeSS / DLSS`** *(1 clique — download oficial verificado com SHA-256)*.
5. Na aba **Gráficos**, confira **`Motor: Nativo v3.1.3`**, **`Series S`**, **`FSR 4 Quality`**, **`AMD FSR 3.1 FG 2x`**, **`AF 16x`**, **`VRAM 6800` (automático)**, **`Stream 2200`**, **`Cache 512 MB`**, **`Modo Boost` marcado** e **`HDR` / `Anti-Lag 2` desmarcados** *(ou clique no botão **`8 GB Campeão`**)*.
6. Na aba **Início**, clique em **`▶ JOGAR`**!
   - *Na 1ª vez no Motor Nativo (ou ao atualizar da `v3.1.0` para `v3.1.3`), o `clancy-native.exe` prepara/atualiza os arquivos nativos localmente. Depois abre em segundos!*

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
