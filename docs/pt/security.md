<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Conceito de segurança

O PaCo pressupõe dois adversários: **atacantes da Internet** (o servidor está publicamente acessível) e
**a criança no PC** (conta padrão do Windows, tecnicamente curiosa, com acesso físico ao PC).

## Servidor

| Medida | Implementação |
|---|---|
| Transporte | Apenas HTTPS (TLS Kestrel próprio com certificado Let's Encrypt, recarregamento automático na renovação), HSTS |
| Autenticação | ASP.NET Core Identity, hashes de palavra-passe PBKDF2, palavra-passe ≥ 12 caracteres |
| 2FA | TOTP (RFC 6238, p. ex., Google Authenticator), **obrigatório** para todas as contas, 8 códigos de emergência |
| Força bruta | Bloqueio da conta após 5 tentativas falhadas (15 min), limitação de taxa por IP nas páginas de início de sessão e na API de dispositivos |
| Contas | Sem auto-registo. As contas são criadas apenas via CLI (superadministrador) ou link de convite (7 dias, utilizável uma única vez). |
| Sessões | Cookies `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict`; token anti-falsificação para todos os formulários; «terminar sessão em todos os dispositivos» |
| Separação por inquilino | Filtro global de consulta EF Core em `FamilyId` para **cada** tabela familiar (padrão: nada visível), além de proteção contra escrita no `SaveChanges`, com testes |
| Proteção do navegador | Content-Security-Policy rigorosa (sem scripts inline), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Dispositivos | Token aleatório próprio por dispositivo (256 bits), apenas o hash SHA-256 é armazenado. Código de vinculação utilizável uma única vez, válido por 24 h. |
| Contentor | Executa como não root, sistema de ficheiros somente leitura, `no-new-privileges`, todas as capacidades removidas |

## Alertas, capturas de ecrã, notificações push

| Tópico | Implementação |
|---|---|
| Minimização de dados | As palavras-chave são verificadas **no PC**. Para o servidor vão apenas correspondências com um excerto máximo de 300 caracteres, nunca chats completos. Não existe keylogger. |
| Capturas de ecrã | Apenas mediante clique explícito dos pais. São guardadas **encriptadas** fora de `wwwroot` usando a Proteção de Dados ASP.NET e apagadas após 7 dias. O acesso ocorre apenas através de uma página autenticada com filtro familiar: um ID desconhecido ou adivinhado resulta em «não encontrado». |
| IDs | GUIDs aleatórios (122 bits). Mesmo um ID conhecido não concede acesso (filtro familiar, testado). |
| Carregamento | Os dispositivos só podem carregar ficheiros para pedidos abertos da própria família para uma criança própria, apenas JPEG, máx. 6 MB. |
| Push | Servidor ntfy próprio: leitura anónima permitida, envio apenas com o token do PaCo. O tópico por família é secreto (128 bits) e pode ser rotacionado. As notificações de iPhone via ntfy.sh não contêm conteúdo. |

## PC das crianças

| Ataque por parte da criança | Contramedida |
|---|---|
| Terminar o programa (Gestor de Tarefas) | O serviço e o agente de sessão executam-se como **SYSTEM**; uma conta padrão não os pode terminar. O serviço reinicia automaticamente após falha. |
| Parar / desinstalar o serviço | Requer direitos de administrador. Na desinstalação, os pais são notificados. Se um PC deixar completamente de se reportar (por exemplo, PaCo desativado), os pais recebem uma mensagem push após um número configurável de dias (padrão: 7, por dispositivo) e outra assim que ele voltar a estar presente. Se o PC estiver na rede do servidor, o monitor opcional da rede doméstica deteta em apenas 15 minutos que o PC está ligado, mas o PaCo permanece silencioso. |
| Editar ficheiro de regras | A pasta `C:\ProgramData\PaCo` é legível apenas por SYSTEM/administradores. As regras são adicionalmente **assinadas pelo servidor** (ECDSA P-256); regras manipuladas ou estranhas são rejeitadas. |
| Copiar dados do dispositivo | O ficheiro `device.bin` está cifrado com DPAPI, vinculado a este PC. |
| Desligar a Internet | As regras continuam válidas **offline**. O tempo é contabilizado localmente e reportado posteriormente. Offline não há tempo **adicional**, exceto através de um código de desbloqueio dos pais. |
| Alterar relógio / fuso horário | As contas padrão não podem ajustar o relógio. O fuso horário é ignorado (prevalece o fuso horário da família). Relógios atrasados são reportados; online utiliza-se a hora do servidor. |
| Servidor falso (redirecionamento DNS/hosts, proxy próprio, “servidor fantasma” com mais tempo) | A ligação usa TLS com verificação normal de certificados; o endereço do servidor está protegido em `C:\ProgramData\PaCo` e o ficheiro hosts só pode ser alterado por administradores. Adicionalmente: regras, tempo adicional e atualizações são **assinadas pela chave do servidor** guardada no momento do pareamento, e também a **hora do servidor** só é válida se assinada, vinculada ao dispositivo e a um número aleatório (nonce) da respetiva solicitação – um servidor falso não pode falsificar regras nem tempo, nem repetir respostas antigas. Tempo não assinado é descartado e reportado aos pais. |
| Adivinhar código de desbloqueio | 100.000 possibilidades; após 5 tentativas falhadas, bloqueio exponencial até 60 min. Os códigos são válidos apenas para uma criança, um dia e uma única vez. |
| Contornar o ecrã de bloqueio (Alt+Tab, tecla Win, Gestor de Tarefas) | O ecrã de bloqueio executa-se num **desktop Windows próprio**. Os programas da criança não estão acessíveis lá, e um monitor regressa imediatamente ao estado anterior. |
| Sabotar o agente de sessão | Se o ecrã de bloqueio não puder ser exibido, a criança é **terminada sessão** (fail closed). |
| Modo de segurança (por exemplo, Shift + Reiniciar → Resolução de Problemas → Configurações de Inicialização, funciona sem palavra-passe de administrador) | O serviço está registado para o modo de segurança (com e sem rede) e bloqueia da mesma forma – verificado na VM de teste. Os pais são notificados de que o PC foi iniciado em modo de segurança. |
| Ferramentas do sistema (Editor do Registo, Linha de Comandos, PowerShell, Hosts de Script, winget) | Políticas de utilizador do Windows na conta da criança (como no Editor de Diretivas de Grupo): `DisableRegistryTools`, `DisableCMD` (ficheiros batch continuam a executar), scripts PowerShell desativados, Windows Script Host desativado, além de `DisallowRun` com todos os programas bloqueados – o Windows recusa a inicialização com uma mensagem. O que ainda assim iniciar, o PaCo termina. Cada ferramenta pode ser bloqueada e desbloqueada individualmente no site; a política correspondente aplica-se automaticamente. As chaves são apenas legíveis pela criança; o PaCo remove exatamente os seus valores quando a conta deixa de ser uma conta infantil ou quando o PaCo é desinstalado. |
| Instalar apps por conta própria (Microsoft Store, winget) | A Loja e o winget estão bloqueados por padrão (desativáveis no site por criança). A política do Windows “Desativar a Loja” só funciona em Enterprise/Education, por isso o PaCo bloqueia a app da Loja diretamente. |
| Renomear programa bloqueado | Adicionalmente, verifica-se o nome original do ficheiro a partir das informações de versão do executável. |
| Outro navegador / Modo incógnito | Políticas de navegador para Edge, Chrome e Firefox (listas de bloqueio, SafeSearch, sem InPrivate). Outros navegadores podem ser bloqueados. As chaves do registo são apenas legíveis pela criança. |
| Várias contas / Troca de utilizador | Cada sessão é monitorizada individualmente. Novas contas Windows aparecem no site. |

## Verificação de Segurança (novembro de 2026)

Um teste de penetração do servidor (site, contas, separação de famílias, interface de dispositivos) e uma verificação de robustez do cliente
Windows não revelaram falhas críticas; a separação de famílias, proteção CSRF, proteção XSS e cabeçalhos de segurança resistiram
todos os testes. Foram corrigidos, entre outros:

- As bibliotecas nativas do cliente são extraídas no diretório protegido `C:\ProgramData\PaCo\bundle` em vez de no `C:\Windows\Temp`, que é gravável por todos
  (anteriormente, seria possível injetar DLLs num processo SYSTEM).
- Ecrã de bloqueio num ambiente de trabalho com nome aleatório, acessível apenas ao SYSTEM; o serviço exige uma confirmação,
  caso contrário a criança é desligada. Se a ligação for interrompida durante o bloqueio, também ocorre o desligamento.
- Pasta de dados: criada na instalação inicial e limpa em cada arranque (proprietários estranhos, permissões próprias,
  atalhos). Atualizações: não seguir atalhos, tamanho limitado, ficheiro bloqueado até ao arranque.
- Documentos assinados têm um tipo (regras, atualização, hora) e não podem ser trocados entre si.
- Códigos de desbloqueio: chave por criança em vez de por família; um PC recebe apenas as chaves das suas crianças.
- Servidor: modelos de dispositivos são aceites apenas como textos conhecidos com marcadores simples (anteriormente podiam
  paralisar páginas), limites de quantidade e prazos de retenção para dados de dispositivos, códigos de autenticador válidos apenas uma vez,
  sessões no lado do servidor (o desligamento termina-as realmente), sem inferências sobre contas existentes, notificação push à família
  quando o operador do servidor convida alguém ou cria um link de acesso, autenticação de dispositivo antes da leitura de dados.
- Regularmente: análise CodeQL e verificação de pacotes vulneráveis (GitHub Actions, semanalmente), Dependabot.

Também implementado (novembro de 2026):

- **Assinatura de versão** com uma chave offline (apenas no PC do desenvolvedor); o servidor aceita apenas versões assinadas.
- **Segredos criptografados**: chaves de 2FA, códigos de emergência, chaves familiares e chaves de assinatura estão armazenados apenas
  criptografados; o conjunto de chaves é criptografado com a chave mestre do `.env` (não na pasta de dados).
  As palavras-passe são, de qualquer forma, guardadas apenas como hash irreversível – nem o operador do servidor as consegue ler.
- **Nova solicitação de palavra-passe** antes de novos códigos de emergência ou da reconfiguração da aplicação de autenticador.
- O superadministrador pode repor **apenas a palavra-passe**, **apenas a 2FA** ou **ambas**. Um link de palavra-passe nunca abre
  a conta sozinho (a 2FA continua necessária); a família recebe uma notificação push em cada caso.
- **Cópia de segurança noturna criptografada** para um segundo NAS (ver docs/operations.md).

## Limitações conhecidas

- **Acesso físico com conhecimentos de administrador ou BIOS** (arranque por USB, adiantar o relógio da BIOS) pode contornar qualquer
  solução de software. Por isso, são necessários uma palavra-passe de BIOS e uma palavra-passe de administrador secreta.
- O **Tempo de estudo** identifica aplicações de estudo pelo nome do programa e pela descrição do programa, e páginas web de estudo pela barra de endereço do
  navegador. Quem alterar deliberadamente a descrição de um jogo poderia disfarçá-lo como aplicação de estudo.
- **Modo de estudo**: o PaCo fecha apenas programas com janela que pertencem à conta da criança, além de leitores de música e audiolivros conhecidos na área de notificação
  e todos os navegadores uma vez no arranque. Um leitor desconhecido que continue a reproduzir em segundo plano sem janela não seria detetado. O Firefox aplica "apenas páginas de estudo" apenas após um reinício (que o PaCo
  provoca ao iniciar o modo de estudo). Páginas individuais são identificadas pelo PaCo através da barra de endereço; se uma página mudar internamente para
  outros conteúdos (por exemplo, outro vídeo do YouTube), o separador é fechado.
- **Vários PCs offline simultaneamente**: cada PC conhece a utilização dos outros apenas até à última ligação.
- O **filtro web** funciona no Edge, Chrome e Firefox. Para um filtro de rede global (todos os dispositivos, incluindo telemóveis), pode-se
  operar adicionalmente um filtro DNS como o AdGuard Home.
- **Deliberadamente não bloqueado**, para manter o PC utilizável: Gestor de Tarefas, Definições/Painel de Controlo, diálogo Executar e programas na pasta do utilizador (AppLocker/Restrição de Software bloquearia jogos como Roblox, Minecraft ou Discord). Uma criança pode usar o Gestor de Tarefas apenas para fechar os seus próprios programas, não o PaCo.
- O instalador não está assinado com código, por isso o Windows SmartScreen mostra um aviso.

## Reportar uma vulnerabilidade de segurança

Por favor, não reportes publicamente como Issue, mas diretamente ao operador do repositório.
