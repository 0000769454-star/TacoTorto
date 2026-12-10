# TACOTORTO - ESTADO DO PROJETO (documento mestre)

> Criado em 2026-12-03 por uma IA que NAO encontrou documento anterior. Tudo abaixo foi VERIFICADO no projeto
> (leitura via MCP for Unity) ou esta marcado como NAO VERIFICADO. Nao apagar. Atualizar ao fim de cada bloco.

## 1. Regras de continuidade
- Nao reiniciar nem repetir etapas concluidas e validadas.
- Divergencia entre este documento e o projeto: preservar arquivos atuais e investigar antes de alterar.
- Nunca marcar bloco como concluido sem teste registrado aqui.
- Nao sobrescrever backups B0, B1, B2, B3 (nem A0, A2).
- Preservar pontuacao, turnos, faltas e reinicio ja validados (BilliardGame.cs).

## 2. Ambiente
- Projeto: TacoTorto | Unity 6000.6.2f1 | URP (PC_RPAsset)
- Cena principal do trabalho: Assets/Scenes/Environments/RanchoDoFerdinando/RanchoDoFerdinando.unity (outras: Game.unity, MainMenu.unity)
- Scripts do Rancho: Assets/Scripts/Environments/RanchoDoFerdinando/ (BilliardGame, CueController, DungBall, Pocket, GameCameraRig, RanchoCharacter, FerdinandoActor, PlayerWalker, Jukebox)
- Scripts auxiliares de teste/medicao (fora de Assets): AgentScripts/*.cs (PhysBase, PhysA, MatchSim, ScratchTest, etc.)

## 3. Backups existentes (AgentScripts/backup/) - verificados por hash em 2026-12-03
| Pasta | Conteudo | Observacao |
|---|---|---|
| B0_estavel | scripts + cena (02/12 20:47) | RanchoCharacter diferente do atual |
| B1_ponte | scripts + cena (02/12 20:53) | RanchoCharacter diferente do atual |
| B2_ciclo_ferdinando | scripts + cena (02/12 20:59) | RanchoCharacter IGUAL ao atual |
| A0_auditoria | scripts + cena + materiais fisicos + Dynamics/Time (03/12 20:36) | pre-fisica |
| A2_rolamento | scripts + cena + materiais fisicos (03/12 20:40) | DungBall.cs diferente do atual; materiais fisicos diferentes do atual |
| A2_pre_validacao | scripts + cena + materiais fisicos + Dynamics/Time + PhysBase/PhysA/baseline (03/12) | estado imediatamente antes da validacao A2; 18 arquivos, hash = projeto na epoca |
| B3_estavel_atual | idem A2_pre_validacao + MatchSim, ScratchTest, PhysA2Check, validacao_A2_resultados.txt | CRIADO apos a validacao A2 (03/12). Nao modificar. |
| B4_pre_angular | 18 arquivos (scripts + cena + materiais + Dynamics/Time + Phys*) | estado imediatamente antes do bloco angular (04/12 UTC). Contem o DungBall.cs ORIGINAL. |
| B4_estavel | B4_pre_angular + DungBall.cs NOVO + validacao_B4_angular.txt + AngSweep/AngFinal/AngAll/HopStress/HopLine + testes | CRIADO apos validacao B4. Versao estavel atual. |
Outros: Backups/RanchoDoFerdinando_20261130_2050, BackupAntesLimpeza/ (cena antiga de sala de aula).
Nao existe pasta A1.

## 4. Estado real vs backups (hash)
- Identicos a B0-B2 e A0/A2: BilliardGame, CueController, Pocket, GameCameraRig, FerdinandoActor, PlayerWalker, Jukebox.
- DIFERENTES de B0-B2: DungBall.cs (rollingDecel, contactOffset), Fisica_Bola/Borda/Feltro, cena .unity.
- Alteracoes de fisica ja presentes no projeto vivo (vs baseline_fisica.txt): atrito dinamico da bola 0,15->0,05; bounce da bola 0,8->0,93; linearDamping 0,7->0,4; bounce da borda 0,6->0,47; rollingDecel 0->0,15.
- Conclusao: houve trabalho de rolamento (A2) apos B2. NAO HA registro de validacao dele. Ultimo backup estavel CONFIRMADO: indeterminado (B2 para scripts de personagem; B3 inexistente).

## 5. Estado dos blocos
| Bloco | Status | Evidencia |
|---|---|---|
| Regras (turnos, pontuacao, falta, reinicio) | CONCLUIDO (declarado pelo usuario como validado) | BilliardGame.cs inalterado desde B0 |
| Personagens / ciclo do Ferdinando / ponte | CONCLUIDO ate B2 (backups existem) | B0, B1, B2; testes nao registrados em texto |
| Auditoria inicial | CONCLUIDA 2026-12-03 (secao 6) | |
| Fisica A2 rolamento | CONCLUIDO / VALIDADO 2026-12-03 | AgentScripts/validacao_A2_resultados.txt; reexecutado e confirmado em 2026-12-03 (PhysBase/PhysA); hashes = A2_pre_validacao |
| Fisica: maxAngularVelocity / rolamento | CONCLUIDO / VALIDADO (efeito colateral documentado) | AgentScripts/validacao_B4_angular.txt; backup B4_estavel (secao 10) |
| Fisica: calibracao da forca da IA, bordas/cacapas (inclui salto na borda), efeito | PENDENTE | |
| Audio de jogo, Jukebox na cena, animais, dialogos | PENDENTE (nao existem) | |

## 6. Auditoria (2026-12-03) - resumo
- Compilacao sem erros; aviso CS0618 em Jukebox.cs:44; erros de pipe do Burst (ruido de ambiente).
- Cena: 602 objetos; 4 bolas, 6 cacapas; so primitivas (0 FBX, 0 AnimationClip, 0 Animator).
- Fisica viva: fixedDt 0,01 (BilliardGame.Awake), solver 12/4, bola 0,17 kg, ContinuousDynamic+Interpolate, maxAngularVelocity 50 rad/s (rolar a 5,5 m/s exigiria ~192), bounce bola-bola 0,93, bola-borda ~0,70, atrito bola-feltro 0,2.
- Cacapas virtuais (distancia do centro, sem collider); bordas planas continuas.
- Tacada define so linearVelocity (maxSpeed 5,5): sem spin/efeito.
- Suspeita (NAO TESTADA): ChooseShot usa so linearDamping e ignora rollingDecel -> forca da IA pode estar descalibrada.
- Audio: AudioManager existe (vem do menu); zero SFX no Rancho; Jukebox.cs completo mas SEM objeto na cena e sem faixas; so 6 AudioClips no projeto.
- Animais: inexistentes. Dialogos: inexistentes (so HUD ShowMessage e Toast).
- Luz: sol + foco de mesa com sombra, 3 pontos; sem lightmaps. TmpCam inativa sobrando na raiz da cena.

## 7. PENDENCIAS DE DECISAO (RESOLVIDAS em 2026-12-03; historico)
1. [RESOLVIDO] Versao estavel: B3_estavel_atual existe (criado apos validar A2); versao estavel atual = B4_estavel.
2. [RESOLVIDO] A2 validado e mantido (criterios na validacao_A2_resultados.txt).

## 8. PROXIMO BLOCO (atualizado em 2026-12-03; ver secao 10)
A2 e maxAngularVelocity JA FEITOS. Proximo, nesta ordem: calibracao da forca da IA (ChooseShot) -> bordas/cacapas (inclui o salto na borda medido no B4) -> efeito. Aguardar autorizacao do usuario.

## 9. Historico de blocos (acrescentar abaixo; formato: data | bloco | arquivos | testes | backups | status)
- 2026-12-03 | Auditoria somente leitura + criacao deste documento | TACOTORTO_ESTADO_DO_PROJETO.md (novo) | nenhum teste de jogo | nenhum backup criado | CONCLUIDO

## 10. Atualizacao 2026-12-03 - validacao A2 e bloco angular (B4)
- Secoes 3 a 8 acima foram atualizadas pontualmente; onde houver divergencia, vale esta secao. Original anterior: AgentScripts/backup/TACOTORTO_ESTADO_pre_B4.md.bak.
- A2 (rolamento): validado. Criterios e resultados em AgentScripts/validacao_A2_resultados.txt. Backup: A2_pre_validacao e B3_estavel_atual.
- B4 (maxAngularVelocity): UNICA alteracao de codigo = DungBall.cs (campo `maxRollingSpeed = 6f`; Awake: `Body.maxAngularVelocity = maxRollingSpeed / Radius` = 209,8 rad/s). O 50 serializado no Rigidbody da cena segue la, mas e sobrescrito no Awake.
- Correcao da auditoria (secao 6): rolar puro a 5,5 m/s NAO exige ~192 rad/s. A bola sai sem spin e so rola a ~5/7 da velocidade: maximo teorico 137 rad/s; omega max observado em tacadas aleatorias de 5,5 m/s = 89 rad/s.
- Resultados chave A2 -> B4: v0<=2,0 m/s IDENTICO; v0=3,5 rola em v=2,02 (antes 1,54) e chega ao fim de 2,2 m com 1,50 m/s (antes 1,13); regras (ScratchTest, MatchSim) intactas; BilliardGame.cs inalterado (hash 3F569CD0FB91).
- EFEITO COLATERAL conhecido: salto da bola ao bater na borda subiu em tacadas >=3,5 m/s (reto a 5,5 m/s: 7,1 -> 14,3 mm; pior caso aleatorio 21,1 mm nos dois). Nenhuma bola saiu da mesa. Pertence ao bloco de bordas. Para reverter: restaurar B4_pre_angular/DungBall.cs.bak.
- NAO VERIFICADO: aparencia visual (so medicoes numericas); colisao bola-bola com spin alto isolada.
- PROXIMO PROBLEMA PRIORITARIO: calibracao da forca da IA (ChooseShot usa so linearDamping, ignora rollingDecel e o deslize; na simulacao a IA/jogador simulado usou power=0,28, o piso do clamp). Depois: bordas/cacapas (salto), efeito.
- Ambiente: Run In Background estava False ao final; Play Mode parado; cena RanchoDoFerdinando salva e sem alteracoes (dirty=False). AgentScripts/ (fora de Assets) contem scripts de teste e backups: apagar so na limpeza final.
- 2026-12-03 | Validacao A2 + bloco angular | DungBall.cs (maxRollingSpeed) | PhysBase, PhysA, PhysA2Check, AngSweep/AngFinal/HopStress/HopLine, ScratchTest, MatchSim (ver validacao_B4_angular.txt) | B4_pre_angular, B4_estavel | CONCLUIDO (efeito colateral: salto de borda)

## 11. Atualizacao 2026-12-03 - calibracao da forca da IA (B5)
- Secoes anteriores valem, exceto onde esta divergir. Original anterior: AgentScripts/backup/TACOTORTO_ESTADO_pre_B5.md.bak. Relatorio completo: AgentScripts/validacao_B5_ia.txt.
- B5: UNICA alteracao de codigo = BilliardGame.cs, so na ChooseShot (linhas 357-495): novas constantes SlideDecel=2,9 / BallTransfer=0,93 / PotMargin=0,15, metodos SimBall e ShotPower, e variaveis bestCut/bestDCG/bestDBP. A formula antiga (linearDamping*dist*1,6+0,8, piso 0,28) foi removida. Pontuacao, turnos, faltas e reinicio: nenhuma linha alterada. Reversao: B5_pre_ia/BilliardGame.cs.bak.
- Modelo: simula a bola (deslize ate rolar, depois v' = -(linearDamping*v + rollingDecel), ambos lidos ao vivo da bola) e calcula a menor tacada que leva a bola alvo ate dBP+0,15 m considerando corte e perda na colisao (0,93*cos). Previsto/medido de distancia ate parar: 2,15/2,18 m (2 m/s), 3,68/3,66 m (3 m/s), 5,29/5,33 m (4 m/s).
- Resultados (mesmas posicoes por semente, aimError=0): tacadas que encacapam 9/24 -> 20/24; bola alvo parando curta 13/24 -> 0/24; faltas 0 -> 0. Conjunto novo de 60: 53/60 (52/54 sem o erro intencional da IA). Partida so do Ferdinando pelo fluxo real: 4/4 mesas limpas, 1,58 tacadas por bola, 0 faltas.
- Achado: os 'curtos' restantes eram, em 5 de 6 casos, o erro intencional da IA (8% de +-3 graus), nao falta de forca. NAO alterado (e design de dificuldade).
- Limitacoes: constantes ajustadas a esta fisica (rodar AgentScripts/Cal.cs e reajustar se o feltro mudar); cortes >=60 graus com tacada forte transferem menos que o modelo; Blocked usa R*1,9 em vez de 2R e pode raspar em bola vizinha (seed 247, fora do escopo); so numerico, sem verificacao visual.
- Backups: B5_pre_ia (27 arquivos), B5_estavel (38 arquivos; hashes dos 9 .cs conferidos).
- PROXIMO PROBLEMA PRIORITARIO: bordas e cacapas (salto da bola em tacadas fortes, efeito colateral do B4) e depois efeito (topspin/backspin). Pendentes herdados: Ferdinando a 324 cm do repouso no GameOver; etapas 2 e 3 do prompt da camera (camera de mira dentro do cranio, mao esquerda, InPosition preso) e lista Ferdinando/Jukebox/menu/limpeza.
- 2026-12-03 | Calibracao da forca da IA | BilliardGame.cs (ChooseShot) | Cal, Trial, Diag/Diag2/Diag3, AiMatch, ScratchTest, MatchSim (ver validacao_B5_ia.txt) | B5_pre_ia, B5_estavel | CONCLUIDO


## 12. Atualizacao 2026-12-03 - salto na borda (B6)
- UNICA alteracao: DungBall.cs (suppressCushionHop). Causa: atrito da borda + rotacao da bola. Salto reto 5,5 m/s 14,3 -> 0,0 mm; pior caso aleatorio 21,1 -> 0,0 mm; e=0,70 e tangencial 0,82 mantidos; sem regressao da IA no A/B. Relatorio: AgentScripts/validacao_B6_bordas.txt.
- Backups: B6_pre_bordas, B6_estavel (ponto de retorno atual).
- Nao verificado: visual; comportamento das cacapas.
- PROXIMO PROBLEMA: efeito (topspin/backspin), somente com autorizacao.
