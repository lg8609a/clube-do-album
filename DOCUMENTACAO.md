# 📖 Documentação Técnica & Arquitetural — Clube do Álbum

Esta documentação serve como referência técnica completa para desenvolvedores, arquitetos e mantenedores do projeto **Clube do Álbum**. Ela detalha o histórico de decisões, as razões arquiteturais por trás de cada escolha, a estrutura de diretórios e arquivos, e o funcionamento das regras de negócio.

---

## 📑 Índice
1. [Visão Geral & Contexto de Negócio](#1-visão-geral--contexto-de-negócio)
2. [Linha do Tempo do Desenvolvimento](#2-linha-do-tempo-do-desenvolvimento)
3. [Decisões de Arquitetura & Justificativas Técnicas](#3-decisões-de-arquitetura--justificativas-técnicas)
4. [Regras de Negócio do Clube](#4-regras-de-negócio-do-clube)
5. [Estrutura Completa de Diretórios e Arquivos](#5-estrutura-completa-de-diretórios-e-arquivos)
6. [Catálogo de Endpoints da API REST](#6-catálogo-de-endpoints-da-api-rest)
7. [Guia de Manutenção, Execução e Deploy](#7-guia-de-manutenção-execução-e-deploy)

---

## 1. Visão Geral & Contexto de Negócio

O **Clube do Álbum** é uma iniciativa entre amigos (~10 membros) dedicada à audição semanal de álbuns musicais completos (com ênfase em Heavy Metal, Rock e vertentes), seguida de encontros periódicos para debate e atribuição de notas.

### O Problema Original
Historicamente, o clube utilizava planilhas manuais (Google Sheets/Excel) para controlar:
- Quais discos já foram ouvidos;
- Quem indicou cada disco;
- As notas individuais dadas por cada membro (de 0.0 a 10.0);
- O ranking geral ordenado pela média aritmética;
- O ranking de curadores (quem recomenda os melhores e os piores discos).

**Dores do modelo antigo:**
- Risco de perda de dados e sobreposição acidental de células;
- Dificuldade para verificar capas, anos de lançamento e links oficiais do Spotify;
- Falta de histórico visual e identidade temática;
- Processo manual e demorado de consolidação de médias e tabelas dinâmicas.

### A Solução
Uma plataforma web completa com:
- Interface moderna estilo **Letterboxd / RateYourMusic**, com estética escura sóbria e elegante;
- Integração nativa com a **API do Spotify** para busca inteligente de metadados e capas;
- Validação automática de regras (ex: cotas de até 2 indicações por membro por semana);
- Gestão de semanas temáticas (*Edições*);
- Cálculo automático de médias com selos de classificação bem-humorados;
- Suporte a migração de dados históricos retroativos da planilha.

---

## 2. Linha do Tempo do Desenvolvimento

A construção do projeto seguiu uma abordagem evolutiva, dividida em fases estratégicas:

### Fase 1: Modelagem Relacional & Setup do Backend (.NET 10)
- Criação da solução `ClubeDoAlbum.Api` utilizando .NET 10 Web API com Entity Framework Core.
- Modelagem das quatro entidades relacionais principais: `User`, `Edicao`, `Album` e `Avaliacao`.
- Configuração do PostgreSQL hospedado na nuvem pelo Supabase.

### Fase 2: O Desafio de Conectividade do Supabase (IPv6 vs IPv4)
- **Problema encontrado:** A conexão direta padrão do Supabase (`db.<ref>.supabase.co:5432`) resolve exclusivamente endereços IPv6 (`AAAA`). Como muitos provedores de internet e redes domésticas no Brasil não possuem roteamento IPv6 nativo ativo, as requisições do EF Core resultavam em `SocketException: No such host is known`.
- **Solução implementada:** Migração da string de conexão para o **Connection Pooler do Supabase** (`aws-1-sa-east-1.pooler.supabase.com:5432`). O pooler disponibiliza registros IPv4 (`A`) na mesma região da AWS em São Paulo, garantindo latência ultrabaixa (~65ms) e estabilidade de conexão.

### Fase 3: Segurança no Banco com Row Level Security (RLS)
- O Supabase expõe por padrão uma API pública PostgREST. Para garantir que ninguém pudesse manipular o banco sem passar pela nossa API .NET, habilitamos políticas de **Row Level Security (RLS)** em todas as tabelas. Como a nossa API conecta utilizando o usuário administrador `postgres`, ela opera acima das restrições de RLS com total segurança.

### Fase 4: Integração com a API do Spotify
- Obtenção e configuração das credenciais `ClientId` e `ClientSecret` no `appsettings.json`.
- Implementação do `SpotifyService.cs` utilizando o fluxo **Client Credentials Flow**:
  - Requisição de token de autenticação via endpoint oficial `https://accounts.spotify.com/api/token`;
  - Cache em memória via `IMemoryCache` (tempo de expiração de 1 hora) para evitar requisições repetidas de token;
  - Parser inteligente com Regex para extrair o ID do álbum a partir de links (`open.spotify.com/album/{id}`);
  - Endpoint de busca textual com múltiplas opções para seleção no frontend.

### Fase 5: Refinamento das Regras de Negócio & Tiers Temáticos
- Ajuste do status dos álbuns para um modelo direto e sem ruídos: apenas `EstaSemana` e `JaOuvido`.
- Criação do `ClassificacaoNotaHelper.cs` com os tiers característicos do clube:
  - `8.0 a 10.0`: **Masterpiece**
  - `7.0 a 7.9`: **É o Aço**
  - `6.0 a 6.9`: **Bom**
  - `4.0 a 5.9`: **Meia Boca**
  - `2.0 a 3.9`: **Ruim**
  - `0.0 a 1.9`: **Absolute Porcaria**
- Criação do endpoint `/api/albums/retroativo` para permitir importar o acervo antigo de reuniões diretamente da planilha com notas em lote, sem passar pela semana atual.

### Fase 6: Criação do Frontend (React + Vite + Tailwind CSS v4)
- Setup do projeto `ClubeDoAlbum.Web` com Vite 8, React 19, TypeScript e o novo compilador do Tailwind CSS v4.
- Criação de todas as páginas:
  - `HomePage`: Hero em formato de disco de vinil giratório, destaque da semana, cotas dos membros e Top 3.
  - `AlbumDetailPage`: Visualização detalhada, capa em alta resolução, controle interativo de nota (0.0 a 10.0 com stepper numérico e slider contínuo) e feed de resenhas dos amigos.
  - `RankingPage`: "O Grande Ranking" com pódio visual (#1, #2, #3) e tabela com filtros por tier.
  - `CuratorsPage`: "Hall da Fama" (melhores curadores) e "Troféu Podrinho" (piores curadores).
  - `CatalogPage`: Acervo com filtros combinados de busca, curador, classificação e ordenação.
  - `MyReviewsPage`: Diário pessoal de avaliações com edição em tempo real de notas e comentários.
  - `ProfilePage`: Configurações do membro (avatar, nome, senha).
  - `EdicoesPage`: Arquivo de todas as edições anteriores, temas, vencedores da semana e médias.

### Fase 7: Suporte a Múltiplos Álbuns & Semanas Temáticas
- Adaptação da regra do clube: cada membro pode indicar **até 2 álbuns por semana temática** (podendo somar 10 álbuns com 5 membros ativos).
- Criação do `EdicoesController.cs` com endpoints para criar temas de semanas, ativá-los e encerrá-los.
- Criação do `CreateEdicaoModal.tsx` para cadastro de novas rodadas.
- Criação da barra de acompanhamento de indicações na Home (`MembroIndicacoesStatusDto`), informando em tempo real quem já enviou 2/2, 1/2 ou 0/2 álbuns.

### Fase 8: Mecanismo de Busca Inteligente no Spotify
- Evolução da busca no modal `+ Indicar Disco`: agora, ao digitar termos gerais como `"Metallica"` ou `"Opeth"`, a aplicação retorna até 10 álbuns compatíveis com capas, anos e artistas para seleção interativa com um clique.

### Fase 9: Correção de Bug de Isolamento de Edições
- **Diagnóstico:** Quando uma nova edição ativa era criada, álbuns de edições anteriores permaneciam com `Status == EstaSemana`, poluindo a contagem de cotas de membros e a exibição da semana ativa.
- **Correção:** Implementação de isolamento estrito no backend:
  - A cota da semana ativa filtra estritamente por `a.EdicaoId == edicaoAtiva.Id && a.Status == EstaSemana`.
  - Ao criar uma nova semana ativa ou finalizar uma existente, todos os álbuns de edições anteriores são automaticamente transicionados para `JaOuvido`.

### Fase 10: Redesign Visual de Alta Fidelidade & Design System (Estilo Lambda.ai & Claude Code)
- Reformulação visual profunda de ponta a ponta sem alterar qualquer regra de negócio ou endpoint existente:
  - **Fundo Atmosférico em Vapour/Mist Dinâmico:** Componente GPU-accelerated em HTML5 Canvas (`VapourBackground.tsx`) com nuvens de fumaça etérea, partículas de cinza/brasas em suspensão e reação suave aos movimentos do cursor do usuário, combinado com grid sutil e vinheta radial.
  - **Lettering em Levitação Atmosférica:** Títulos em alta resolução utilizando `Space Grotesk`, `Plus Jakarta Sans` e `JetBrains Mono`, com animação de flutuação suave (`vapour-float`), gradiente cromático reflexivo (`text-shimmer`) e brilho difuso.
  - **Tokens de Produto & Glassmorphism:** Painéis com superfície fosca de vidro (`backdrop-blur-xl`), bordas de precisão capilar (`border-white/[0.08]`) e iluminação interna chanfrada (`inset 0 1px 0 rgba(255,255,255,0.08)`).
  - **Vinil Realista & Equalizador Sonoro:** Ranhuras de vinil com reflexo anular de luz (`vinyl-grooves`), rotação mecânica em hover e animação de ondas sonoras de frequência (`SoundwaveVisualizer.tsx`).
  - **Selos e Badges de Joalheria:** Redesenho completo do `TierBadge.tsx` com micro-indicadores luminosos pulsantes para cada uma das 6 faixas temáticas (*Masterpiece*, *É o Aço*, *Bom*, *Meia Boca*, *Ruim*, *Absolute Porcaria*).

### Fase 11: Correção na Contagem de Avaliações das Edições
- **Diagnóstico:** Ao retornar da página de detalhes após salvar uma nota, o álbum da semana na landing page voltava a exibir "Aguardando as primeiras avaliações da rodada!".
- **Causa Raiz:** O endpoint `GET /api/edicoes/ativa` (e `GetAllEdicoes`) carregava os álbuns vinculados sem incluir a relação `.Include(e => e.Albuns).ThenInclude(a => a.Avaliacoes)`. Consequentemente, `a.Avaliacoes` vinha `null` e o DTO mapeava `TotalAvaliacoes = 0`.
- **Solução Aplicada:**
  - Inclusão de `.Include(e => e.Albuns).ThenInclude(a => a.Avaliacoes)` em todos os métodos de consulta do `EdicoesController.cs`.
  - Atualização no frontend para considerar a nota calculada `(destaque.totalAvaliacoes > 0 || destaque.notaMedia > 0)` e sincronizar `albunsSemana` com as avaliações recém-registradas.

### Fase 12: Países de Origem das Bandas (MusicBrainz) & Tracklist Compacta Integrada
- **Detecção do País de Origem da Banda:**
  - Como a API do Spotify não disponibiliza país de origem ou nacionalidade dos artistas/bandas, integramos o backend com a **MusicBrainz API** (`IMusicBrainzService`).
  - Durante o cadastro do álbum (ou sob demanda ao abrir a página de detalhes), a API consulta o artista no MusicBrainz e salva o código ISO 3166-1 alpha-2 (`PaisOrigem`, ex: `GB`, `US`, `BR`, `SE`, `DE`) na coluna `albums.PaisOrigem`.
  - **Compatibilidade Cross-Platform de Bandeiras (`CountryFlag.tsx`):** Devido a uma limitação conhecida do sistema operacional Windows (a fonte *Segoe UI Emoji* deliberadamente não renderiza glifos de bandeiras nacionais e exibe códigos de texto como *"GB"*), o componente utiliza imagens em alta definição via `flagcdn.com` com bordas suaves e tooltip nativo em português (*"Reino Unido"*, *"Suécia"*, *"Brasil"*), garantindo fidelidade visual em qualquer sistema operacional.
- **Lista de Músicas Integrada ao Card Principal (`AlbumTracklist.tsx`):**
  - Implementação do método `GetAlbumTracksAsync` no `SpotifyService.cs`, consultando `GET /v1/albums/{id}/tracks` com cache em memória de 24 horas (`IMemoryCache`).
  - **Decisão Arquitetural:** Para não inflar o banco de dados com centenas de faixas estáticas, as músicas são recuperadas **sob demanda** via Spotify ID apenas quando a página de avaliação do álbum é aberta.
  - **Layout & UX:** As faixas são renderizadas diretamente na coluna de detalhes do álbum (imediatamente abaixo do nome da banda/ano e acima da nota), em fonte reduzida e discreta, sem botões de expandir/colapsar e com rolagem suave (`max-h-48 overflow-y-auto`), mantendo o bloco do álbum perfeitamente centralizado e balanceado em relação à capa.

### Fase 13: Ajuste Flexível da Data da Reunião pelo Administrador
- **Contexto & Necessidade:** Em semanas temáticas ativas, imprevistos de agenda dos membros frequentemente exigem remarcar a reunião. Anteriormente, a data não podia ser editada sem encerrar a semana e recriá-la.
- **Implementação no Backend:**
  - Criação do endpoint seguro `PATCH /api/edicoes/{id}/data-reuniao` com payload `AtualizarDataReuniaoDto { dataReuniao }`.
  - Validação estrita de perfil: apenas administradores do clube (`IsAdmin`) têm permissão para disparar essa alteração.
  - A operação altera **exclusivamente a coluna `DataReuniao`** da edição, preservando integralmente o tema, o status e todos os álbuns e resenhas vinculados à rodada.
- **Implementação no Frontend:**
  - Criação e montagem do modal `EditDataReuniaoModal.tsx` na `HomePage.tsx` e `EdicoesPage.tsx` com calendário interativo escuro e botão opcional de "Limpar Data".
  - O botão da data exibe o ícone de edição e abre o modal imediatamente ao clique do administrador, enquanto membros comuns visualizam a data em modo somente leitura.

### Fase 14: Rolagem Horizontal de Discos & Histórico Completo de Indicações por Membro
- **Barra de Rolagem Horizontal Interativa ("Discos da Edição"):**
  - **Problema:** No carrossel superior da Home, quando uma semana temática recebia mais de 5 ou 6 discos, os álbuns da ponta direita ficavam ocultos sem barra de rolagem visual, dependendo exclusivamente das setas do teclado.
  - **Solução Implementada:** Remoção do ocultamento (`scrollbar-none`) e criação de estilização customizada (`.custom-horizontal-scrollbar`) com trilho escuro, indicador rosa sutil (`rgba(244, 63, 94, 0.5)`) e cantos arredondados, permitindo arrastar com mouse em qualquer navegador desktop. Além disso, foram inseridos botões direcionais no cabeçalho com rolagem assistida e suave (`ChevronLeft` e `ChevronRight` com `scrollBy`).
- **Página de Perfil e Histórico do Curador (`/curador/:userId`):**
  - **Contexto & Necessidade:** O ranking de curadores exibia de forma resumida apenas o melhor e o pior disco indicado por cada amigo. Os membros precisavam de um espaço dedicado para explorar o histórico completo de recomendações de cada colega ordenado por notas.
  - **Implementação no Backend:**
    - Criação do endpoint `GET /api/auth/users/{id:guid}` no `AuthController.cs` para recuperação dos dados públicos do membro.
    - Utilização do filtro existente `GET /api/albums?userId={id}` e `GET /api/reviews/user/{id}`.
  - **Implementação no Frontend (`CuratorProfilePage.tsx`):**
    - Perfil completo com avatar, selo de colocação no ranking de curadores, média geral ponderada das indicações e classificação (`TierBadge`).
    - Métricas em cards: total de indicações, total avaliado, melhor e pior recomendação.
    - Listagem de discos indicados ordenados por nota média decrescente por padrão, com badges de colocação (`#1`, `#2`), bandeira do país da banda, ano e links diretos para avaliação e Spotify.
    - Alternador de abas permitindo alternar entre **"Discos Indicados"** e **"Avaliações Feitas pelo Membro"**.
    - Links para o perfil de curador integrados no Ranking de Curadores (`CuratorsPage.tsx`), na Home (`HomePage.tsx`), nas Edições (`EdicoesPage.tsx`) e na tela de detalhes do álbum (`AlbumDetailPage.tsx`).

### Fase 15: Remoção do Cadastro Retroativo & Exclusão Segura de Edições
- **Contexto & Diagnóstico:** A funcionalidade de cadastro retroativo via planilha (out-of-band), concebida originalmente para permitir a importação de históricos legados, tornou-se desnecessária e de alto risco após o início oficial do clube com dados reais. Um usuário a utilizou por engano, gerando uma semana arquivada indevida (*"Edição #2 • Livre"*) com o álbum *"The Quantum Enigma (B-Sides)"*.
- **Limpeza do Banco de Dados em Produção:** Execução de rotina de purga direta no Supabase via pooler em São Paulo, removendo em cascata as resenhas, o álbum acidental e a Edição #2, restaurando o clube ao estado íntegro com a Edição #1 ativa.
- **Refatoração no Backend (.NET 10):**
  - Remoção definitiva do endpoint `POST /api/albums/retroativo` e dos métodos auxiliares `ObterOuCriarUsuarioAsync` e `ObterOuCriarEdicaoAsync` em `AlbumsController.cs`.
  - Remoção dos DTOs `CadastrarAlbumRetroativoDto` e `RetroAvaliacaoItemDto` em `AlbumDtos.cs`.
  - Criação do endpoint seguro `DELETE /api/edicoes/{id:guid}` em `EdicoesController.cs` com validação de administrador (`IsAdmin`), permitindo à moderação remover edições indesejadas com exclusão em cascata de discos vinculados.
- **Refatoração no Frontend (React):**
  - Simplificação total de `AddAlbumModal.tsx`: eliminação da aba/botão de cadastro retroativo, campos de edição/tema manuais e lista de resenhas em lote. O modal agora é 100% focado no fluxo oficial de indicações da semana temática ativa, com busca no Spotify e validação de cotas (máx. 2 álbuns por membro).
  - Atualização do serviço `api.ts`, removendo `createRetroativo` e adicionando `deleteEdicao`.

### Fase 16: Checklist Pessoal da Rodada & Indicadores Visuais de Avaliação Individual
- **Contexto & Diagnóstico:** Com a expansão para até 10 álbuns por semana temática (até 2 indicações por membro ativo), tornou-se difícil para os amigos lembrarem individualmente quais discos da rodada já haviam avaliado e quais ainda faltavam escutar antes da reunião.
- **Implementação no Backend (.NET 10):**
  - **Identificação Contextual via JWT:** Utilização da claim `ClaimTypes.NameIdentifier` para identificar o membro autenticado em requisições de listagem (`GET /api/albums`, `GET /api/edicoes/ativa`, `GET /api/edicoes`, `GET /api/albums/{id}`).
  - **Enriquecimento do DTO (`AlbumResponseDto`):** Inclusão dos campos `MinhaNota` (`decimal?`) e `JaAvaliadoPorMim` (`bool`), populados de forma atômica e com custo O(1) diretamente a partir da relação com a tabela `avaliacoes`. Se o usuário for anônimo, os campos retornam `null` e `false`.
- **Implementação no Frontend (React):**
  - **Meu Checklist da Rodada (Home):** Painel dinâmico posicionado acima dos discos da semana contendo contagem de discos avaliados vs. pendentes, barra de progresso visual gradiente (0 a 100%) e selo de celebração (*"100% Concluído 🎉"*).
  - **Filtro em Pílulas:** Botões de alternância instantânea (*"Todos"*, *"🔥 Faltam Ouvir"* e *"✅ Já Avaliados"*) para filtrar o carrossel horizontal de discos da edição.
  - **Tratamento Visual nos Discos:**
    - **Álbuns Avaliados:** Ganham opacidade atenuada suave (`opacity-75`), ícone de confirmação esmeralda (`✓`) e badge com a nota pessoal dada (`★ 8.5`).
    - **Álbuns Pendentes:** Mantêm 100% de brilho e destaque com indicador âmbar pulsante.
  - **Hero do Vinil & Grid:** Se o disco em foco já foi avaliado pelo membro, o botão principal transiciona para *"Editar Minha Nota & Review"* e exibe um selo verde de alta visibilidade com a nota pessoal atribuída.

### Fase 17: Redimensionamento e Destaque do Avatar no Perfil do Curador
- **Contexto & Necessidade:** No perfil dedicado de curador do membro (`/curador/:userId`), a foto do avatar de tamanho padrão (`w-20 h-20`) ficava desproporcionalmente pequena em relação ao cabeçalho e às capas dos discos exibidos na página.
- **Implementação no Frontend (React):**
  - **Novo Padrão Visual em `UserAvatar.tsx`:** Adição do modificador de tamanho `size="2xl"` (`w-48 h-48 sm:w-56 sm:h-56 md:w-64 md:h-64`), conferindo ao avatar as exatas proporções quadradas e imponentes de uma capa de disco de vinil (`rounded-2xl`), com borda chanfrada reflexiva e sombra profunda (`shadow-[0_25px_60px_-15px_rgba(0,0,0,0.9)]`).
  - **Alinhamento Responsivo em `CuratorProfilePage.tsx`:** Reorganização do cabeçalho da página para layout flexível e balanceado (`flex-col sm:flex-row items-center sm:items-start`), mantendo a foto em evidência ao lado do nome do curador, badges de posição no ranking e média geral das indicações.

### Fase 18: Média Ponderada para Indicações Próprias (Peso 0.5 para o Curador)
- **Contexto & Diagnóstico:** Após a primeira reunião oficial presencial do clube, os membros acordaram que era injusto e enviesado que a nota atribuída pelo próprio curador ao disco que ele mesmo escolheu tivesse o mesmo peso das notas dos demais amigos (por exemplo, um curador atribuir nota 10 para inflar o resultado de sua própria indicação).
- **Regra de Negócio (Média Ponderada):**
  - **Nota do Curador:** Recebe **peso 0.5** (metade do peso) quando avalia o álbum que ele mesmo indicou (`av.UserId == album.IndicadoPorUserId`).
  - **Notas dos Demais Membros:** Recebem **peso normal 1.0**.
  - **Fórmula:** $\text{Média} = \frac{\sum (N_i \times P_i)}{\sum P_i}$ arredondada para 1 casa decimal.
- **Implementação no Backend (.NET 10):**
  - Criação da classe estática `CalculoNotaHelper.cs` em `Common/` com o método `CalcularMediaPonderada`.
  - Atualização do endpoint de registro de notas (`ReviewsController.cs`) para acionar o recálculo ponderado a cada nota nova ou editada.
  - Inclusão de rotina de verificação e sincronização automática em `Program.cs` na inicialização do container.
  - **Recálculo Retroativo em Produção:** Execução de rotina via Npgsql contra a base de dados do Supabase, recalculando retroativamente a média de todos os álbuns da 1ª rodada (6 álbuns ajustados para os novos valores mais justos).
- **Implementação no Frontend (React):**
  - **Aviso na Área de Avaliação (`AlbumDetailPage.tsx`):** Quando o membro logado é o curador daquele álbum, surge um aviso informativo com a balança da justiça (`⚖️`) explicando a regra de peso 0.5.
  - **Badge na Lista de Resenhas dos Amigos:** O voto do curador agora exibe a etiqueta destacada `Curador • Peso 0.5`, dando total transparência para o grupo.

### Fase 19: Selamento de Avaliações em Semanas Encerradas, Avaliação Tardia Retroativa & Bypass Administrativo
- **Contexto & Diagnóstico:** Durante o encerramento da rodada, dois comportamentos foram identificados:
  1. *Manipulação tática de rankings:* Membros que já haviam dado nota podiam alterar seus votos após a reunião ao ver os resultados finais consolidados.
  2. *Membros atrasados ou novos integrantes:* Participantes que não conseguiram votar a tempo (ou que entraram no clube após o encerramento da semana) ficavam impossibilitados de opinar e contribuir para o catálogo histórico.
- **Regras de Negócio Implementadas:**
  - **Selamento de Avaliações em Semanas Concluídas:** Uma vez encerrada a semana temática (`AlbumStatus.JaOuvido` ou `EdicaoStatus.Finalizada`), membros que já registraram suas avaliações durante a rodada ativa têm seus votos e resenhas **selados permanentemente** no histórico do clube (bloqueio `HTTP 403 Forbidden`).
  - **Chance Única Retroativa (Late Submission):** Membros que não avaliaram o disco a tempo (ou novos participantes do clube) possuem **uma única oportunidade retroativa** para registrar sua nota e resenha. No exato instante em que a avaliação é gravada e a média recalculada, ela transiciona para o estado selado e não poderá mais ser editada.
  - **Bypass de Administrador:** Membros administradores (`IsAdmin == true`) mantêm permissão especial de bypass tanto no backend quanto no frontend, podendo editar e corrigir avaliações seladas para sanar erros de digitação (ex: membro que digitou nota 1.0 por engano querendo dar 10.0).
- **Implementação no Backend (.NET 10):**
  - Em `ReviewsController.cs` (`CreateOrUpdateReview`):
    - Verificação de semana encerrada: `bool semanaEncerrada = album.Status == AlbumStatus.JaOuvido || (album.Edicao != null && album.Edicao.Status == EdicaoStatus.Finalizada);`.
    - Verificação de permissão administrativa: extração e validação de claims JWT `ClaimTypes.NameIdentifier` para checar `caller.IsAdmin`.
    - Bloqueio com `StatusCode(403, ...)` se `semanaEncerrada && review != null && !isCallerAdmin`.
    - Se `review == null`, permite a criação normal (chance única), aplicando o recálculo ponderado de notas imediatamente.
  - Em `ReviewDtos.cs` e `ReviewsController.cs` (`GetReviewsByUser`): inclusão do campo `AlbumStatus` no DTO `UserReviewDetailDto` para permitir que o frontend identifique se o álbum pertence a uma rodada já finalizada.
- **Implementação no Frontend (React):**
  - **`AlbumDetailPage.tsx`:**
    - Para avaliações seladas (`isReviewLocked`): Oculta o formulário de edição e exibe um painel de leitura seguro com ícone de cadeado (`Lock`), selo *"Avaliação Selada no Histórico"* e o comentário/nota imutáveis.
    - Para avaliações tardias (`isLateSubmission`): Exibe banner azul com ícone de relógio (`Clock`) alertando que a submissão é definitiva e altera o botão para *"Confirmar Minha Avaliação (Definitiva)"*.
    - Para administradores (`isAdminBypass`): Exibe badge roxa com escudo (`Shield`) indicando modo de correção administrativo e altera o botão para *"Salvar Correção (Admin)"*.
  - **`MyReviewsPage.tsx`:**
    - Avaliações de discos já ouvidos exibem a pílula desabilitada `<Lock /> Selada` no lugar do botão de edição para usuários comuns.
    - Administradores visualizam o botão `Editar (Admin)` com ícone de escudo para correções emergenciais.

### Fase 20: Visualização Linear Expansível (Top 3 & Linhas Únicas) na Tela de Edições & Arquivo
- **Contexto & Diagnóstico:** Na página de *"Edições & Arquivo"*, a exibição dos álbuns em formato de grid multidimensional (3 a 4 colunas) fragmentava a leitura visual da ordem das notas. Como os discos eram ordenados por nota da esquerda para a direita e depois quebravam para as linhas inferiores, o usuário não tinha uma percepção imediata e hierárquica do ranking da semana.
- **Implementação no Frontend (React):**
  - **Componente `AlbumRowItem` (`EdicoesPage.tsx`):**
    - Cada álbum agora é apresentado em **linha única horizontal**, com alinhamento estrito de cima para baixo.
    - **Posicionador de Ranking:** Badges com destaque especial para os três primeiros colocados (`#1` dourado metálico com glow, `#2` prata/zinco, `#3` bronze e `#4+` sutil).
    - **Metadados Completos:** Capa quadrada com zoom suave no hover, título, artista, ano de lançamento e perfil do curador que indicou o disco.
    - **Nota Média & Tier:** Caixa com nota numérica destacada (`★ 8.7`), badge de classificação de tier e botão de ação direta (*"Avaliar →"* para a semana ativa ou *"Ver →"* para semanas finalizadas).
  - **Controle Expansível (Top 3 Inicial):**
    - Por padrão, edições com mais de 3 álbuns exibem apenas as **3 maiores notas** da semana, mantendo a tela compacta, limpa e sem rolagem excessiva.
    - Botão de expansão contextual com ícones de chevron:
      - Recolhido: *"Ver todos os 10 álbuns da edição (+7 álbuns) ↓"*
      - Expandido: *"Recolher para o Top 3 ↑"*
    - Suporte unificado tanto para a **Edição Ativa** em andamento quanto para o **Arquivo de Semanas Anteriores**.

### Fase 21: Ajuste da Cota de Indicações (1 Álbum por Membro por Semana)
- **Contexto & Decisão do Clube:** Com a expansão do clube e a chegada de novos membros, a cota de 2 álbuns por pessoa gerava um volume de audições muito elevado para a rotina semanal. O grupo decidiu limitar a cota para **1 álbum por membro** por semana temática ativa.
- **Implementação no Backend (.NET 10):**
  - **`AlbumsController.cs`:** Atualização da validação de regras de negócio para barrar indicações adicionais quando `countJaIndicados >= 1`, retornando mensagem explicativa `HTTP 400 Bad Request`.
  - **`EdicoesController.cs` & `EdicaoDtos.cs`:** Atualização da propriedade `LimiteMaximo` de 2 para 1 em `MembroIndicacoesStatusDto`, ajustando dinamicamente o cálculo de `PodeIndicarMais`.
- **Implementação no Frontend (React):**
  - **`HomePage.tsx`:** Ajuste dos cards de cota pessoal para o formato `{m.totalIndicados}/1`, exibindo o ícone esmeralda de concluído logo na 1ª indicação, e atualização dos contadores de discos possíveis.
  - **`AddAlbumModal.tsx` & `CreateEdicaoModal.tsx`:** Atualização de avisos, travas de formulário e textos descritivos para refletir a nova regra de 1 disco.
  - **`EdicoesPage.tsx`:** Atualização da legenda informativa da semana para *"Regra: 1 por membro"*.

### Fase 22: Blindagem de Segurança da API REST, Autenticação Estrita & Proteção contra IDOR
- **Contexto & Diagnóstico:** Durante validação técnica feita pelos membros do clube, foi identificada uma vulnerabilidade crítica (IDOR / Personificação) em `POST /api/reviews` que permitia alterar avaliações de terceiros (e herdar privilégios de administrador em rodadas encerradas) apenas informando `userId` no body sem token JWT. Uma auditoria adicional também revelou endpoints de escrita/administração sem `[Authorize]`, fallback de chave JWT hardcoded em `Program.cs`/`TokenService.cs`, troca de senha sem validar `senhaAtual`, exposição de e-mails em endpoints públicos e CORS totalmente aberto.
- **Implementação no Backend (.NET 10):**
  - **`Program.cs` & `TokenService.cs`:** Remoção de chaves JWT hardcoded; inicialização agora exige `Jwt:Key` / `Jwt__Key` com no mínimo 32 caracteres. CORS agora suporta lista configurável via `Cors:AllowedOrigins` / `Cors__AllowedOrigins` (com alerta no startup quando não definida).
  - **`ReviewDtos.cs` & `ReviewsController.cs`:** Remoção do campo `UserId` de `CreateReviewDto`, adição de `[Authorize]` em `POST /api/reviews`, remoção dos fallbacks inseguros (`request.UserId` e `else if (user.IsAdmin)`) e verificação de `IsAdmin` exclusivamente no usuário autenticado no banco.
  - **`AlbumsController.cs`:** `[Authorize]` em `POST /api/albums` (identidade derivada do JWT; indicação em nome de terceiro e status inicial diferente de `EstaSemana` restritos a Admin), além de `[Authorize]` + checagem de `IsAdmin` no banco em `PATCH /api/albums/{id}/status` e `DELETE /api/albums/{id}`.
  - **`EdicoesController.cs`:** `[Authorize]` + checagem de `IsAdmin` no banco em todos os endpoints de escrita (`POST /api/edicoes`, `/encerrar`, `/ativar`, `PATCH /data-reuniao` e `DELETE /api/edicoes/{id}`), removendo o fallback de role do token.
  - **`AuthController.cs`:** Exigência obrigatória de `SenhaAtual` válida via BCrypt em `PUT /api/auth/password`. Adição de `MapToPublicUserDto` ocultando `Email` nos endpoints públicos (`GET /api/auth/users`, `GET /api/auth/users/{id}`), assim como nas projeções públicas de `UserDto` nos demais controllers.
  - **`appsettings.Example.json`:** Inclusão do exemplo de configuração `Cors:AllowedOrigins`.
- **Implementação no Frontend (React):**
  - **`services/api.ts`:** Remoção de `userId` de `reviewsApi.createReview` e obrigatoriedade de `senhaAtual` em `authApi.updatePassword`.
  - **`ProfilePage.tsx`:** Adição do campo `"Senha Atual"` no formulário de alteração de senha.
  - **`AddAlbumModal.tsx`:** Mensagem amigável solicitando login para usuários não autenticados.
  - **`HomePage.tsx` & `EdicoesPage.tsx`:** Exibição dos botões de gestão de edições (`Mudar / Nova Edição`, `Definir Tema`, `Nova Semana Temática`, `Encerrar Semana`) restrita a administradores.

### Fase 23: Código de Convite no Cadastro, Validação Obrigatória no Spotify & Rate Limiting
- **Contexto & Diagnóstico:** Novo teste de validação apontou duas brechas de regra de negócio após a blindagem de JWT: (1) cadastro aberto em `POST /api/auth/register` permitindo criação livre de contas com JWT imediato (spam/Sybil), e (2) `POST /api/albums` aceitando metadados arbitrários (`titulo`, `artista`, `spotifyId` falsos) sem validar existência real na API do Spotify. Também havia risco de brute-force/abuso por ausência de rate limiting.
- **Implementação no Backend (.NET 10):**
  - **Código de Convite (`AuthDtos.cs`, `AuthController.cs`, `appsettings.Example.json`):** `POST /api/auth/register` exige `CodigoConvite` correspondente a `Auth:InviteCode` (`Auth__InviteCode`), validado em tempo constante (`CryptographicOperations.FixedTimeEquals` sobre SHA-256). Se a variável não estiver configurada, o cadastro fecha automaticamente (fail-closed, `403 Forbidden`).
  - **Validação no Spotify (`SpotifyService.cs`, `AlbumsController.cs`):** `GetAlbumByIdAsync` valida formato Base62 de 22 caracteres e retorna `null` em `400`/`404`. `POST /api/albums` exige que o álbum seja encontrado diretamente na API oficial do Spotify (`spotifyId` ou `spotifyInput`) e usa exclusivamente os metadados oficiais retornados por ela.
  - **Rate Limiting & Forwarded Headers (`Program.cs`, `AuthController.cs`, `AlbumsController.cs`, `ReviewsController.cs`):** Configuração de `ForwardedHeadersOptions` (proxy reverso) e políticas `FixedWindowRateLimiter`: `"auth"` (10 req/min por IP em `/login` e `/register`) e `"write"` (30 req/min por usuário em `POST /api/albums` e `POST /api/reviews`), retornando `HTTP 429 Too Many Requests` com mensagem JSON amigável.
- **Implementação no Frontend (React):**
  - **`services/api.ts`, `AuthContext.tsx` & `RegisterPage.tsx`:** Inclusão do campo obrigatório `"Código de Convite do Clube"` no cadastro.
  - **`LoginPage.tsx`:** Diferenciação entre erro de conexão com o servidor e erro de credenciais inválidas.

### Fase 24: Nota do Curador na Indicação do Álbum
- **Contexto & Necessidade:** A pedido dos membros, ao indicar o disco da semana o curador agora pode registrar uma breve explicação com os motivos da escolha, o significado pessoal do álbum ou pontos de destaque para a audição.
- **Implementação no Banco de Dados & Backend (.NET 10):**
  - **Entidade & Migration (`Album.cs`, `20261229113620_AddNotaCuradorToAlbum`):** Adição da coluna opcional `NotaCurador` (`text NULL`) na tabela `albums` no PostgreSQL (Supabase).
  - **DTOs & Controllers (`AlbumDtos.cs`, `AlbumsController.cs`, `EdicoesController.cs`):** Inclusão de `NotaCurador` em `CreateAlbumDto` e `AlbumResponseDto`, validação de limite de 1000 caracteres e novo endpoint autenticado `PATCH /api/albums/{id}/nota-curador` (com rate limiting `"write"`), permitindo edição posterior exclusivamente pelo próprio curador ou administrador.
- **Implementação no Frontend (React):**
  - **`types/index.ts` & `services/api.ts`:** Inclusão de `notaCurador` na tipagem `Album` e método `albumsApi.updateNotaCurador`.
  - **`AddAlbumModal.tsx`:** Novo campo opcional `Nota do Curador` (`textarea`, até 1000 caracteres com contador).
  - **`HomePage.tsx` ("Esta Semana"):** Painel de citação estilizado no destaque do Vinil 3D (com suporte a quebras de linha) e prévia compacta em até 2 linhas nos cards do grid semanal.
  - **`AlbumDetailPage.tsx`:** Seção dedicada `"Nota do Curador"` exibindo o texto completo e permitindo criação/edição inline pelo curador que indicou o disco ou por administradores.

### Fase 25: Faixas Favoritas do Álbum & Destaque da Galera
- **Contexto & Necessidade:** Permitir que cada membro marque suas músicas favoritas do disco (sem limite de quantidade) diretamente na tracklist da página de avaliação, exibindo-as como tags junto com sua resenha e destacando as faixas mais votadas pelo grupo.
- **Implementação no Banco de Dados & Backend (.NET 10):**
  - **Entidade, DbContext & Migration (`Avaliacao.cs`, `AppDbContext.cs`, `AddFaixasFavoritasToAvaliacao`):** Adição da coluna `FaixasFavoritas` (`text[] NOT NULL DEFAULT '{}'::text[]`) na tabela `avaliacoes` no PostgreSQL (Supabase). Por viver na tabela `avaliacoes`, respeita automaticamente o selamento de semanas encerradas (e o bypass de Admin) e não depende de novas chamadas ao Spotify para exibição.
  - **DTOs & Controllers (`ReviewDtos.cs`, `ReviewsController.cs`, `AlbumsController.cs`):** `CreateReviewDto.FaixasFavoritas` nullable (preservando faixas salvas em edições parciais como em *Minhas Avaliações*), sanitização com trim, deduplicação case-insensitive e retorno em `ReviewResponseDto` e `UserReviewDetailDto`.
- **Implementação no Frontend (React):**
  - **`AlbumTracklist.tsx`:** Botão de estrela (`★`) ao lado de cada música para favoritar/desfavoritar (enquanto a avaliação estiver aberta), realce visual nas faixas escolhidas e contador **Destaque da Galera** (`★ N`) com destaque âmbar para as mais votadas.
  - **`AlbumDetailPage.tsx`:** Envio das faixas favoritas junto com nota/resenha, bloco de tags selecionadas no formulário com remoção rápida (`×`), exibição na avaliação selada e em *"Avaliações dos Amigos"*.
  - **`MyReviewsPage.tsx` & `CuratorProfilePage.tsx`:** Exibição das tags douradas das músicas favoritas em cada avaliação.

### Fase 26: Respostas às Reviews & Sistema de Upvote/Downvote
- **Contexto & Necessidade:** Os membros pediram interação direta com as avaliações dos colegas, podendo responder/comentar em reviews específicas e votar com *Upvote* ou *Downvote* (apenas um por avaliação, sem permitir voto na própria review).
- **Implementação no Banco de Dados & Backend (.NET 10):**
  - **Entidades & Migration (`AvaliacaoResposta.cs`, `AvaliacaoVoto.cs`, `AppDbContext.cs`, `AddReviewRepliesAndVotes`):**
    - Tabela `avaliacao_respostas`: respostas vinculadas a `avaliacoes` e `users` com FK `CASCADE`, limite de 1000 caracteres, índice composto `(AvaliacaoId, CreatedAt)` e RLS habilitado.
    - Tabela `avaliacao_votos`: votos vinculados a `avaliacoes` e `users` com FK `CASCADE`, `UNIQUE(AvaliacaoId, UserId)`, check constraint `"Valor" IN (-1, 1)` e RLS habilitado.
  - **DTOs & Endpoints (`ReviewDtos.cs`, `ReviewsController.cs`, `AlbumsController.cs`):**
    - Retorno de `Upvotes`, `Downvotes`, `MeuVoto` e `Respostas` (ordenadas cronologicamente) em `GET /api/albums/{id}` e `GET /api/reviews/album/{albumId}` usando `.AsSplitQuery()`.
    - `POST /api/reviews/{reviewId}/vote` (`[Authorize]`, rate limit `"write"`): bloqueia auto-voto (`400 Bad Request`), registra, alterna (upvote ↔ downvote) ou remove o voto ao clicar novamente no mesmo botão.
    - `POST /api/reviews/{reviewId}/replies` (`[Authorize]`, rate limit `"write"`): publica resposta em qualquer review (até 1000 caracteres).
    - `DELETE /api/reviews/replies/{replyId}` (`[Authorize]`, rate limit `"write"`): exclusão restrita ao autor da resposta ou administrador.
- **Implementação no Frontend (React):**
  - **`ReviewCard.tsx`:** Novo componente modular com botões de *Upvote* / *Downvote* (desabilitados na própria review e para visitantes deslogados), thread de respostas cronológica com rolagem suave, formulário inline para responder e exclusão pelo autor/Admin.
  - **`AlbumDetailPage.tsx`:** Integração do `ReviewCard` com atualização imediata de estado local ao votar, responder ou excluir respostas.

---

## 3. Decisões de Arquitetura & Justificativas Técnicas

```mermaid
flowchart TD
    UserClient["Navegador (React 19 + Vite + Tailwind v4)"]
    
    subgraph BackendAPI [ASP.NET Core 10 Web API]
        AuthController["AuthController\n(JWT & BCrypt)"]
        AlbumsController["AlbumsController\n(CRUD & Cotas)"]
        EdicoesController["EdicoesController\n(Semanas & Cotas)"]
        ReviewsController["ReviewsController\n(Upsert & Médias)"]
        RankingController["RankingController\n(Leaderboards)"]
        SpotifyController["SpotifyController\n(Proxy Seguro)"]
        
        SpotifyService["SpotifyService\n(Client Credentials + IMemoryCache)"]
        DbContext["AppDbContext\n(Entity Framework Core 10)"]
    end
    
    SpotifyAPI["Spotify Web API\n(api.spotify.com)"]
    SupabaseDB[("PostgreSQL na Nuvem\n(Supabase Connection Pooler IPv4)")]

    UserClient -->|"Requisições REST (Axios + JWT)"| BackendAPI
    SpotifyController --> SpotifyService
    AlbumsController --> SpotifyService
    SpotifyService -->|"Token & Search (Cache 1h)"| SpotifyAPI
    DbContext -->|"Npgsql TCP 5432"| SupabaseDB
```

### 3.1. Por que ASP.NET Core (.NET 10)?
- **Performance de Nível Empresarial:** O runtime do .NET está entre os mais velozes do mundo em benchmarks web (TechEmpower).
- **Tipagem Estrita e Confiabilidade:** Elimina erros comuns de tipagem em tempo de compilação.
- **Injeção de Dependência Nativa:** O container nativo do ASP.NET Core gerencia ciclo de vida de `HttpClient`, `DbContext` e serviços com limpeza automática de conexões.

### 3.2. Proxy do Spotify no Backend (Por que não chamar direto no React?)
- **Segurança Absoluta do Client Secret:** Se chamássemos o Spotify diretamente no navegador do usuário, o `ClientSecret` da nossa aplicação estaria exposto no código JavaScript compilado, permitindo que qualquer pessoa roubasse as credenciais.
- **Economia de Cotas e Latência (IMemoryCache):** O token de acesso do Spotify dura 1 hora. O backend armazena o token em cache e o reutiliza para todas as requisições de todos os membros, minimizando chamadas externas e prevenindo bloqueios por *Rate Limit*.

### 3.3. Autenticação Stateless com JWT e BCrypt
- **JWT (JSON Web Token):** A API é puramente stateless (sem sessão em memória no servidor), permitindo que o backend escale horizontalmente ou rode em contêineres sem depender de sessões sticky.
- **BCrypt:** Senhas de membros nunca são salvas em texto puro; são protegidas com algoritmos de hash com *salt* criptográfico contra ataques de dicionário e *rainbow tables*.

### 3.4. PostgreSQL no Supabase com Pooler IPv4
- **Dados Relacionais Consistentes:** Integridade referencial com chaves estrangeiras entre `users`, `edicoes`, `albums` e `avaliacoes`.
- **Connection Pooler IPv4:** Evita limitações de rede locais de provedores brasileiros sem suporte pleno a IPv6.

### 3.5. Frontend com Vite + Tailwind CSS v4
- **Vite 8:** Compilação em milissegundos via esbuild e Rollup, garantindo experiência de desenvolvimento extremamente fluida.
- **Tailwind CSS v4:** Motor moderno de CSS que gera apenas as classes utilizadas na produção, com tamanho final de CSS inferior a 60 KB.

---

## 4. Regras de Negócio do Clube

### 4.1. Escala de Notas e Classificação
Toda nota deve ser um valor decimal entre **0.0 e 10.0** com precisão de uma casa decimal (ex: `8.5`, `9.2`). As faixas de classificação são calculadas dinamicamente:

| Faixa de Nota | Classificação | Tom Visual | Significado |
|---|---|---|---|
| **8.0 a 10.0** | **Masterpiece** | Dourado metálico | Obra-prima indiscutível, essencial para o gênero |
| **7.0 a 7.9** | **É o Aço** | Verde esmeralda | Disco excelente, pesado, sem gorduras |
| **6.0 a 6.9** | **Bom** | Azul aço | Disco sólido, vale a audição completa |
| **4.0 a 5.9** | **Meia Boca** | Cinza zinco | Mediano, tem momentos bons mas derrapa |
| **2.0 a 3.9** | **Ruim** | Laranja queimado | Fraco, produção questionável ou canções descartáveis |
| **0.0 a 1.9** | **Absolute Porcaria** | Carmesim escuro | Desastre sonoro, bomba total |

### 4.2. Média Ponderada da Rodada (Regra de Imparcialidade do Curador)
Para assegurar a justiça no cálculo das notas e eliminar o viés de autoindicação:
- **Nota do Curador para o Próprio Álbum:** Possui **peso 0.5** (metade do peso).
- **Notas dos Demais Membros:** Possuem **peso normal 1.0**.
- **Fórmula:**
  $\text{Média Final} = \frac{(N_{\text{curador}} \times 0.5) + \sum (N_{\text{amigo}} \times 1.0)}{0.5 + \text{Total de Amigos}}$
- Se o curador não tiver avaliado seu próprio álbum ou a indicação for coletiva, todas as notas concorrem com peso 1.0.

### 4.3. Status do Álbum e da Edição
- **Status do Álbum:**
  - `EstaSemana`: O disco está na rodada ativa e os membros devem ouvi-lo e avaliá-lo.
  - `JaOuvido`: O disco já passou pelo debate do clube e agora reside permanentemente no catálogo histórico e nos rankings.
- **Status da Edição (Semana Temática):**
  - `Planejada`: Tema cadastrado para o futuro.
  - `EmAndamento`: Edição ativa corrente. Todos os álbuns adicionados na semana associam-se a ela.
  - `Finalizada`: Rodada encerrada; todos os discos que pertenciam a ela são arquivados como `JaOuvido`.

### 4.4. Regra de Cotas de Indicação
- Cada membro ativo tem direito a indicar **1 álbum por semana temática ativa**.
- O backend valida a quantidade de álbuns vinculados ao ID do membro para aquela edição ativa:
  $$\text{Total Indicados} = \text{Count}(\text{EdicaoId} = \text{Ativa} \land \text{UserId} = \text{Membro} \land \text{Status} = \text{EstaSemana})$$
- Se o valor for $\ge 1$, a API bloqueia a requisição retornando `HTTP 400 Bad Request`.
- O frontend exibe indicadores de progresso (`0/1`, `1/1` com selo verde de concluído).

### 4.5. Recálculo Imediato de Médias Ponderadas (Upsert)
- Cada membro só pode avaliar uma única vez o mesmo álbum (garantido por restrição única no banco: `UNIQUE(AlbumId, UserId)`).
- Durante a semana ativa, se o membro enviar uma nova nota para um disco que já avaliou, o sistema atualiza a nota existente.
- A cada avaliação criada ou editada, a média ponderada do álbum é recalculada instantaneamente:
  $$\text{NotaMedia} = \text{Round}\left(\frac{(N_{\text{curador}} \times 0.5) + \sum (N_{\text{amigo}} \times 1.0)}{0.5 + \text{Total de Amigos}}, 1\right)$$

### 4.6. Selamento de Avaliações em Semanas Encerradas & Chance Única Retroativa
- **Selamento Permanente:** Quando a edição da semana é encerrada (`EdicaoStatus.Finalizada` ou `AlbumStatus.JaOuvido`), os membros que já haviam registrado suas notas têm seus votos e comentários selados permanentemente no acervo do clube. Nenhuma edição posterior é permitida (`HTTP 403 Forbidden`), prevenindo distorções nos rankings.
- **Chance Única Retroativa:** Usuários que não avaliaram o álbum enquanto a semana estava aberta (ou que ingressaram no clube após a data) podem registrar sua avaliação a qualquer momento no passado. O sistema concede exatamente uma submissão inicial; a partir do momento em que é gravada, a nota passa a ser selada como as demais.
- **Bypass de Administrador:** Administradores do clube possuem privilégio de bypass nos endpoints e telas para efetuar correções pontuais em notas e resenhas seladas em caso de erro comprovado de preenchimento.

### 4.7. Leaderboards
- **O Grande Ranking:** Lista álbuns ordenados por `NotaMedia DESC`.
- **Ranking de Curadores (Hall da Fama vs Troféu Podrinho):**
  - Calcula a média das notas de todos os álbuns indicados por cada membro:
    $$\text{MediaCurador} = \frac{\sum \text{NotaMedia dos Discos Indicados pelo Membro}}{\text{Total de Discos Indicados}}$$
  - Identifica o melhor e o pior disco de cada curador para alimentar as premiações da rodada.

---

## 5. Estrutura Completa de Diretórios e Arquivos

### 5.1. Backend (`ClubeDoAlbum.Api`)

```
ClubeDoAlbum.Api/
├── Common/
│   ├── CalculoNotaHelper.cs            # Cálculo de média ponderada (peso 0.5 para o curador)
│   └── ClassificacaoNotaHelper.cs      # Mapeia notas numéricas (0.0 - 10.0) para os 6 tiers textuais
├── Controllers/
│   ├── AlbumsController.cs             # CRUD de álbuns, busca, cadastro retroativo e validação de cotas
│   ├── AuthController.cs               # Registro, login JWT, dados do usuário logado e alteração de perfil/senha
│   ├── EdicoesController.cs            # Gestão de semanas temáticas, encerramento de rodadas e cotas dos membros
│   ├── RankingController.cs            # Leaderboards de álbuns e ranking de curadores (Hall da Fama / Podrinho)
│   ├── ReviewsController.cs            # Criação, edição de avaliações, recálculo de médias e diário pessoal
│   └── SpotifyController.cs            # Proxy seguro para busca e resolução de álbuns via Spotify API
├── Data/
│   └── AppDbContext.cs                 # Configuração do EF Core, mapeamento de tabelas, índices únicos e conversões de enums
├── DTOs/
│   ├── AlbumDtos.cs                    # Contratos de transferência para criação e retorno de álbuns
│   ├── AuthDtos.cs                     # Contratos para autenticação, atualização de perfil e senha
│   ├── EdicaoDtos.cs                   # Contratos para semanas temáticas e tracking de cotas
│   ├── RankingDtos.cs                  # Contratos para tabelas de rankings e estatísticas de curadores
│   └── ReviewDtos.cs                   # Contratos para avaliações e histórico individual
├── Models/
│   ├── Entities/
│   │   ├── Album.cs                    # Entidade Álbum (SpotifyId, Título, Artista, Capa, Status, NotaMedia)
│   │   ├── Avaliacao.cs                # Entidade Avaliação (Nota, Comentário, Data, Relação Álbum/Usuário)
│   │   ├── Edicao.cs                   # Entidade Edição/Semana (Tema, Número, DataReunião, Status)
│   │   └── User.cs                     # Entidade Usuário (Nome, Email, SenhaHash, AvatarUrl, IsAdmin)
│   └── Enums/
│       ├── AlbumStatus.cs              # Enum: EstaSemana, JaOuvido
│       └── EdicaoStatus.cs             # Enum: Planejada, EmAndamento, Finalizada
├── Services/
│   ├── Auth/
│   │   ├── ITokenService.cs            # Interface de geração de tokens JWT
│   │   └── TokenService.cs             # Implementação da assinatura e claims JWT (30 dias)
│   └── Spotify/
│       ├── ISpotifyService.cs          # Interface de comunicação com o Spotify
│       ├── SpotifyService.cs           # Implementação com Client Credentials, cache de token e busca
│       └── SpotifySettings.cs          # Mapeamento do ClientId e ClientSecret do appsettings.json
├── Properties/
│   └── launchSettings.json             # Perfis de inicialização (porta 5046)
├── Program.cs                          # Ponto de entrada, configuração de middlewares, CORS, DI e JWT Bearer
├── appsettings.json                    # Strings de conexão, chaves JWT e credenciais do Spotify
└── ClubeDoAlbum.Api.csproj             # Arquivo de projeto .NET 10 e dependências NuGet
```

### 5.2. Frontend (`ClubeDoAlbum.Web`)

```
ClubeDoAlbum.Web/
├── src/
│   ├── components/
│   │   ├── AddAlbumModal.tsx           # Modal duplo: Indicação para a semana (com cota) ou Cadastro Retroativo
│   │   ├── AlbumCard.tsx               # Card estilo Letterboxd com capa, selo de nota e efeito hover
│   │   ├── CreateEdicaoModal.tsx       # Modal para cadastro de novas semanas temáticas e regras
│   │   ├── EditDataReuniaoModal.tsx    # Modal para alteração exclusiva da data da reunião pelo admin
│   │   ├── CountryFlag.tsx             # Renderizador de bandeiras e tooltips de nacionalidade da banda
│   │   ├── AlbumTracklist.tsx          # Painel retrátil com a lista oficial de faixas do disco
│   │   ├── Navbar.tsx                  # Barra de navegação responsiva em vidro fosco com atalhos e menu
│   │   ├── ScoreInput.tsx              # Componente tátil com slider contínuo, steppers e nota /10
│   │   ├── SoundwaveVisualizer.tsx     # Equalizador estético de ondas sonoras e frequência musical
│   │   ├── TierBadge.tsx               # Selo de joalheria com micro-pips luminosos por faixa de nota
│   │   └── VapourBackground.tsx        # Fundo dinâmico GPU-canvas com fumaça etérea e partículas reativas ao mouse
│   ├── context/
│   │   └── AuthContext.tsx             # Contexto global de autenticação (usuário logado, token, login, logout)
│   ├── pages/
│   │   ├── AlbumDetailPage.tsx         # Página de detalhes, curador destacado, player Spotify e reviews dos amigos
│   │   ├── CatalogPage.tsx             # Catálogo de álbuns com busca instantânea e filtros por curador e tier
│   │   ├── CuratorsPage.tsx            # Leaderboard de curadores com toggle Hall da Fama / Troféu Podrinho
│   │   ├── EdicoesPage.tsx             # Arquivo de edições temáticas passadas, vencedores e rodada ativa
│   │   ├── HomePage.tsx                # Tela principal: disco no vinil, vitrine da semana e cotas da galera
│   │   ├── LoginPage.tsx               # Formulário de autenticação
│   │   ├── MyReviewsPage.tsx           # Diário de avaliações do membro com edição in-place
│   │   ├── ProfilePage.tsx             # Edição de dados cadastrais, avatar e redefinição de senha
│   │   └── RegisterPage.tsx            # Cadastro de novos membros do clube
│   ├── services/
│   │   └── api.ts                      # Instância do Axios com interceptor de JWT e chamadas à API
│   ├── types/
│   │   └── index.ts                    # Definições de tipos TypeScript compartilhadas em toda a aplicação
│   ├── App.tsx                         # Definição de rotas do React Router e modais globais
│   ├── index.css                       # Importação do Tailwind CSS v4 e estilizações de animação
│   └── main.tsx                        # Ponto de montagem da aplicação React no DOM
├── index.html                          # Template HTML com fontes e metatags
├── package.json                        # Dependências npm e scripts de build
├── tsconfig.json                       # Configuração do TypeScript
└── vite.config.ts                      # Configuração do Vite com plugin do Tailwind CSS v4
```

---

## 6. Catálogo de Endpoints da API REST

A API escuta por padrão em `http://localhost:5046/api`.

### 6.1. Autenticação & Membros (`/api/auth`)
- `POST /api/auth/register`: Cadastra um novo membro. O primeiro usuário cadastrado torna-se administrador automaticamente.
- `POST /api/auth/login`: Valida email/senha e retorna o token JWT e dados do membro.
- `GET /api/auth/me` *(Requer JWT)*: Retorna os dados do membro logado.
- `PUT /api/auth/profile` *(Requer JWT)*: Atualiza o nome de exibição e link do avatar.
- `PUT /api/auth/password` *(Requer JWT)*: Altera a senha do membro logado com validação da senha atual.
- `GET /api/auth/users`: Lista todos os membros cadastrados no clube (para dropdowns de curadoria).

### 6.2. Semanas Temáticas & Edições (`/api/edicoes`)
- `GET /api/edicoes`: Lista todas as edições anteriores e ativas com seus respectivos discos e notas.
- `GET /api/edicoes/ativa`: Retorna a edição temática atualmente em andamento (ou `null` se não houver).
- `GET /api/edicoes/ativa/membros-status`: Retorna em tempo real quantas indicações cada membro já realizou na semana ativa (cota `0/2`, `1/2` ou `2/2`).
- `POST /api/edicoes`: Cria uma nova semana temática. Se `ativarImediatamente = true`, encerra a semana anterior e passa seus discos para `JaOuvido`.
- `POST /api/edicoes/{id}/encerrar`: Finaliza a rodada da semana e arquiva seus discos como ouvidos.
- `POST /api/edicoes/{id}/ativar`: Ativa uma edição existente como a rodada da semana.
- `PATCH /api/edicoes/{id}/data-reuniao` *(Requer Admin)*: Atualiza exclusivamente a data da reunião de uma edição sem alterar tema, status ou álbuns vinculados.

### 6.3. Álbuns (`/api/albums`)
- `GET /api/albums?status={status}&edicaoId={id}&userId={id}`: Lista álbuns com filtros opcionais. Quando filtrado por `status=EstaSemana`, respeita a edição ativa.
- `GET /api/albums/{id}`: Retorna os detalhes completos de um álbum, notas de todos os membros e resenhas.
- `POST /api/albums`: Indica um novo álbum para a semana ativa. Valida duplicatas, busca metadados no Spotify e valida a cota de 2 indicações do membro.
- `PATCH /api/albums/{id}/status`: Altera manualmente o status do álbum (`EstaSemana` $\leftrightarrow$ `JaOuvido`).
- `DELETE /api/albums/{id}`: Remove um álbum do acervo (e suas avaliações em cascata).

### 6.4. Avaliações & Resenhas (`/api/reviews`)
- `POST /api/reviews`: Cria ou atualiza a nota (0.0 a 10.0) e resenha de um membro para um álbum, recalculando a média imediatamente.
- `GET /api/reviews/album/{albumId}`: Lista todas as avaliações de um álbum específico.
- `GET /api/reviews/user/{userId}`: Retorna o diário completo de discos avaliados por um membro.

### 6.5. Leaderboards & Rankings (`/api/ranking`)
- `GET /api/ranking?apenasAvaliados=true`: Retorna a lista de todos os discos ouvidos ordenados da maior nota para a menor.
- `GET /api/ranking/curators?ordem=desc`: Retorna o ranking de curadores (*Hall da Fama* se `desc`, *Troféu Podrinho* se `asc`).

### 6.6. Proxy do Spotify (`/api/spotify`)
- `GET /api/spotify/search?query={texto}&limit=10`: Retorna até N opções de álbuns do Spotify com capas e anos.
- `GET /api/spotify/resolve?input={linkOuNome}`: Resolve um álbum único via link direto ou texto.
- `GET /api/spotify/album/{id}`: Consulta dados de um álbum diretamente pelo Spotify ID.

---

## 7. Guia de Manutenção, Execução e Deploy

### 7.1. Execução Local
1. **Iniciar a API:**
   ```powershell
   cd ClubeDoAlbum.Api
   dotnet run --launch-profile http
   ```
2. **Iniciar o Frontend:**
   ```powershell
   cd ClubeDoAlbum.Web
   npm run dev
   ```

### 7.2. Compilação para Produção
- **Backend:**
  ```powershell
  cd ClubeDoAlbum.Api
  dotnet publish -c Release -o ./publish
  ```
- **Frontend:**
  ```powershell
  cd ClubeDoAlbum.Web
  npm run build
  ```
  Os arquivos estáticos otimizados serão gerados na pasta `dist/`.

### 7.3. Diretrizes de Deploy
- **Backend (.NET API):** Pode ser hospedado gratuitamente ou a baixo custo em plataformas como **Render**, **Railway** ou **Fly.io** utilizando contêiner Docker. Configure as variáveis de ambiente equivalentes ao `appsettings.json`: `ConnectionStrings__DefaultConnection`, `Spotify__ClientId`, `Spotify__ClientSecret`, `Jwt__Key` (obrigatória, mínimo 32 caracteres aleatórios), `Auth__InviteCode` (obrigatória para liberar novos cadastros somente com código de convite) e, opcionalmente (recomendado em produção), `Cors__AllowedOrigins` (lista de origens permitidas separadas por vírgula, ex: `https://seu-app.vercel.app`).
- **Frontend (SPA React):** Pode ser hospedado gratuitamente na **Vercel**, **Cloudflare Pages** ou **Netlify**, apontando a variável de ambiente `VITE_API_URL` para o endereço da API em produção.
- **Banco de Dados:** O Supabase já está em nuvem com alta disponibilidade na AWS São Paulo (`sa-east-1`).
