# BrejalVI Beta 0.6

**BrejalVI Beta 0.6** é um fork experimental de camada de compatibilidade para **Windows / D3D12** baseado em **`ka1qux/clancy-larp v3.1.11` (`Motor Nativo`)** (`4dd41feb`, licença **GPL-3.0-or-later**), otimizado especialmente para **GPUs de 8 GB VRAM e PCs com 16 GB RAM**, com foco em **fluidez cravada (`58,7 FPS` médios / `p50 = 60 FPS` com `Intel XeSS FG 2x + XeLL`)**, **imagem limpa sem recorte sob veículos**, **proteção automática contra estouro de VRAM** e interface limpa no **`BrejalVI-Launcher.exe`**.

> **Aviso legal:** este repositório e suas *Releases* **não contêm** arquivos do jogo (`game_scarlett_master.exe`, `clancy-game.exe`, `render.pack`), saves, caches de shader nem DLLs proprietárias de terceiros. Cada usuário gera os arquivos nativos localmente a partir da sua própria cópia legal do jogo.

---

## Como baixar (Update ou Full)

Acesse [**Releases → `v0.6-beta`**](https://github.com/BrejalVI/BrejalVI-Beta/releases/latest):

- **Já tem a `v0.5-beta` (ou anterior)?**
  Baixe **`BrejalVI-Beta-v0.6-update.zip`**, extraia dentro da sua pasta antiga e clique em **Substituir os arquivos no destino**. *(Preserva seus saves em `data\` / `run-data\`, seu `launcher-settings.ini` e suas DLLs em `bin\`!)*
  - *Dica ao atualizar:* abra o launcher, vá em **Gráficos** e clique em **`8 GB Campeão`** para aplicar o novo perfil `v0.6` (`FSR 4 Quality 0.667` + `Intel XeSS FG 2x + XeLL` + `GI Low`). Na aba **Update**, certifique-se de ter baixado o **XeSS** (`Baixar FSR / XeSS / DLSS`).
- **Primeira instalação?**
  Baixe **`BrejalVI-Beta-v0.6-full.zip`**, extraia em uma pasta simples e abra **`BrejalVI-Launcher.exe`**.

---

## Novidades da Beta 0.6

### 1. Base atualizada de `v3.1.3` → `ka1qux/clancy-larp v3.1.11` (`4dd41feb`, `lto = "thin"`)
Salto de **8 versões upstream** de estabilidade e gestão de VRAM para placas de 8 GB:
- **Liberação nativa de heaps RT ociosos em placas AMD Radeon (`v3.1.10+`):** quando a VRAM aperta, blocos de *render targets* inativos há `300` frames (`5 s`) voltam automaticamente para o sistema, evitando o acúmulo silencioso de `~670–800 MiB` em RDNA 3 — **sem as travas de `Evict+MakeResident`** das versões intermediárias (`v3.1.6–v3.1.9`).
- **Alívio progressivo de texturas por uso (`v3.1.11`):** quando a placa chega perto do limite real do Windows, as texturas bem distantes baixam suavemente de nível (mantendo as de perto nítidas) para impedir o despejo abrupto de VRAM que derrubava o FPS para `6–15`.
- **Estruturas de Ray Tracing aguardam espaço livre + correções de falhas conhecidas do título (`v3.1.11`).**
- **Mantidos os ajustes BrejalVI para 8 GB VRAM / 16 GB RAM:**
  - `CLANCY_HOST_CACHE=512` (`rows.rs` com controle via variável de ambiente no launcher).
  - `CLANCY_SERIES_S_POOL=0` (`-922 MiB` VRAM preservados).
  - `CLANCY_NATIVE_RENDER_GPU_UPLOAD=0` (`-1,3 GB` VRAM economizados em 8 GB).
  - `CLANCY_STREAM_BUDGET_MB=2200` (mantém RAM física livre sem paginação pesada).

### 2. Troca do Frame Generation padrão para **`Intel XeSS FG 2x + XeLL`**
- **Fim do glitch de recorte branco embaixo dos carros em movimento:** testes A/B em alta velocidade comprovaram que o `AMD FSR 3.1 FG` gerava um recorte serrilhado claro na sombra sob a traseira/rodas dos veículos em desoclusão.
- **`Intel XeSS FG 2x + XeLL`** eliminou **100%** desse artefato visual e, combinado à gestão de VRAM da `v3.1.11`, ainda manteve **`-433 MiB` a menos de VRAM média** do que na `v0.5-beta`!

### 3. Resultado real validado em **`1h15m`** contínuos (`RX 7600 8 GB / Ryzen 7 3800X / 16 GB RAM`)
Medição contínua no `native.log` (`132.634` frames em `4.521 s`, Windows 11 Build 26100 com SAM ativo, perfil **`8 GB Campeão`**: `FSR 4 Quality 0.667` + `nitidez 0.7` + `Intel XeSS FG 2x + XeLL` + `GI Low`):

| Métrica | `v0.5-beta` (`v3.1.3` + FSR FG) | **`v0.6-beta` (`v3.1.11` + XeSS FG)** |
| --- | ---: | ---: |
| **Estabilidade** | `0` crashes / `0` panics | **`0` crashes / `0` panics / `0` frames descartados** |
| **FPS mostrados (FG 2x)** | `54,2` média (`p50 = 57`) | **`58,7` média (`p50 = 60`, `p10 = 54`, máx `62`)** |
| **FPS base nativo** | `27,3–29,1` média | **`29,35` média (`p50 = 30,00`, mín absoluto `20,00`)** |
| **Amostras `< 20 FPS`** | `0,6%` | **`0,0%` (`0` de `901` amostras!)** |
| **VRAM média** | `6.757 MiB` | **`6.324 MiB` (`-433 MiB` mais leve!)** |
| **Recorte branco sob carros** | Presente (`FSR 3.1 FG`) | **Eliminado (`Intel XeSS FG 2x`)** |

### 4. `BrejalVI-Launcher.exe` Beta 0.6
- Atualizado para **`Motor Nativo v3.1.11`** (e modo Normal `brejalvi.exe` também compilado na base `v3.1.11`).
- **Perfil `8 GB Campeão`** atualizado com **`FSR 4 Quality` (`0.667`, nitidez `0.7`)**, **`Intel XeSS FG 2x + XeLL`**, `draw_distance = 90%`, `car_detail_distance = 75%`, `texture_detail = 1 level down`, `sharper_textures = on`, `GI/mirror/reflection/volumetrics/bvh/deepsurface = low` e sombras limpas (`shadow_soft_shadows = default`, `shadow_alpha_shadow_quality = default`, `small_cull_threshold = default`).
- Removido o workaround temporário de `CLANCY_RT_STAYS_MAPPED` (agora nativo na `v3.1.10+`).
- **`Modo Boost`** fecha navegadores, Discord, Spotify, Epic, OBS, **Steam** (`steam.exe -shutdown`) e a janela do **Adrenalin** antes de iniciar — e reabre automaticamente ao sair *(exceto o Adrenalin)*.
- **Sem `Clancy Launcher.exe`**, sem links de apoio/Discord/Ko-Fi/Pix, com logo e ícone próprios e **`0` vazamentos de caminhos locais**.

---

## Projetos usados como referência

- **[`ka1qux/clancy-larp`](https://github.com/ka1qux/clancy-larp)** *(base `v3.1.11`, commit `4dd41feb` — GPL-3.0-or-later)*
- **`PengVIn`** *(`0.3.1` — referência conceitual)*
- **`victory-bogdy`** *(`V2.6` / `V2.7.0`)*
- **[`larp-more-better`](https://github.com/larp-more-better/larp-more-better)** *(`v0.8.1`)*
- **`skuza-oss/vodka`** *(`v0.9.0`)*

---

## Passo a passo para instalar e jogar (Full)

1. Baixe **`BrejalVI-Beta-v0.6-full.zip`** em [**Releases**](https://github.com/BrejalVI/BrejalVI-Beta/releases/latest) e extraia (ex.: `C:\Jogos\BrejalVI-Beta-0.6`).
2. Abra **`BrejalVI-Launcher.exe`**.
3. Clique em **Procurar** e aponte para a pasta que contém **`game_scarlett_master.exe`**.
4. Na aba **Update**, clique em **`Baixar FSR / XeSS / DLSS`** *(1 clique — download oficial verificado com SHA-256)*.
5. Na aba **Gráficos**, confira **`Motor: Nativo v3.1.11`**, **`Series S`**, **`FSR 4 Quality`**, **`Intel XeSS FG 2x + XeLL`**, **`AF 16x`**, **`VRAM 6800` (automático)**, **`Stream 2200`**, **`Cache 512 MB`**, **`Modo Boost` marcado** e **`HDR` / `Anti-Lag 2` desmarcados** *(ou clique no botão **`8 GB Campeão`**)*.
6. Na aba **Início**, clique em **`▶ JOGAR`**!
   - *Na 1ª vez no Motor Nativo (ou ao atualizar de versões anteriores para `v3.1.11`), o `clancy-native.exe` prepara/atualiza os arquivos nativos localmente. Depois abre em segundos!*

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
