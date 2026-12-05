<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Proteção infantil para Windows, autoalojado

**➡ Site do projeto com imagens e guia de configuração: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

O PaCo limita o **tempo de ecrã** das crianças em PCs com Windows, filtra **sites web e programas** e mostra aos pais
**em tempo real**, quem está atualmente no PC e por quanto tempo. O servidor roda no seu próprio servidor doméstico (Docker). Não há cloud nem
assinatura, e os dados das crianças não saem da sua própria rede.

> Criado como substituto do Microsoft Family Safety, que em nossa casa parava de aplicar limites de tempo após algumas semanas.

## Funcionalidades

**Para os pais (interface web, também no telemóvel)**
- Visão geral por criança: utilizado hoje, tempo restante, *está atualmente no PC*, programa atual, estado por dispositivo (online/offline)
- Um toque para **+15 / +30 / +60 minutos** ou “hoje ilimitado”. Se o PC estiver online, aplica-se em poucos segundos.
- **Bloquear agora** (individualmente ou todas as crianças)
- **Códigos de desbloqueio** (por exemplo, “30 minutos”). Funcionam mesmo quando o PC da criança está **offline**, e aplicam-se apenas
  a essa criança, apenas hoje e apenas uma vez.
- Plano semanal: minutos por dia e período permitido (por exemplo, 14:00–19:00), com opção de copiar para outros dias
- Vários PCs: tempo diário para todos os PCs em conjunto ou por PC; PCs individuais (por exemplo, portátil da escola) sem limite de tempo
- **Limites de tempo para apps, sites web e categorias** (por exemplo, “Jogos 60 min”, “Vídeos 30 min”) – conta-se apenas o que está
  em primeiro plano; depois disso, os programas são fechados e os sites bloqueados até à meia-noite
- **Tempo de estudo**: apps e sites de estudo em primeiro plano não consomem tempo de PC
- **Modo de estudo** (opcional): quando o tempo se esgota, apps de estudo, sites de estudo e **ferramentas de apoio** (por exemplo,
  calculadora) permanecem utilizáveis – também **páginas ou vídeos individuais** (por exemplo, exatamente um vídeo do YouTube, sem outro acesso ao YouTube).
  Todo o resto é fechado, páginas externas incorporadas permanecem bloqueadas, a música em segundo plano para.
- **Exercícios por tempo extra** (Língua Portuguesa e Matemática, ensino básico conforme normas KMK): cada exercício gerado de novo, por exemplo,
  compreensão leitora com histórias sempre novas; dificuldade 1–10 fixa ou automática; X minutos por exercício resolvido;
  opcional “primeiro estudar, depois tempo de PC”; estatísticas sobre que tipos de perguntas são mais difíceis
  Outras línguas: exercícios de leitura e matemática são traduzidos e verificados com uma IA gratuita (localmente com Ollama ou DeepL Free)
  `python tools/exercises/build_bank.py --lang fr`; textos da interface da mesma forma com
  `python tools/i18n/ai_translate.py`; tudo em conjunto, a qualquer hora: `python tools/ai/run_all.py`
- Quando o tempo se esgota, opcionalmente **ecrã de bloqueio** ou **terminar sessão imediatamente**, sempre com som desativado antes; aviso 5 e 1 minuto antes
- Programas bloqueados, sites bloqueados (com modelos), SafeSearch, proteção juvenil do YouTube, sem navegação privada,
  bloqueio de outros navegadores
- Estatísticas: histórico de 14 dias, programas por dia, eventos (bloqueado, sessão terminada, código errado …)
- Avisos: conta infantil com direitos de administrador, dispositivo offline há muito tempo, relógio alterado, desinstalação
- **Alertas**: palavras-chave (suicídio, drogas, violência, conteúdo sexual, bullying, grooming, extremismo, personalizadas) em
  pesquisas, títulos de janelas e chats são detetadas **localmente**. É reportado apenas o acerto com um breve trecho,
  **imediatamente como notificação push no telemóvel** através de um [ntfy](https://ntfy.sh) autoalojado. Para palavras-chave relacionadas com suicídio, a criança
  vê uma oferta de ajuda.
- **Captura de ecrã sob pedido**: guardada encriptada, visível apenas para a própria família, apagada após 7 dias.
  A criança é opcionalmente informada.
- **Família**: os pais convidam outros progenitores para a sua família.
- **Verificação de segurança** do PC da criança (na configuração e diariamente): conta padrão, palavra-passe de administrador, UAC,
  antivírus, firewall, SmartScreen, conta de convidado, início de sessão automático. Onde possível, com correção automática.
- **Atualização automática** dos PCs sob pedido. As atualizações chegam apenas através do seu próprio servidor e apenas assinadas.
- **Localização** por dispositivo (sob / mediante solicitação / a cada 15 minutos) através do serviço de localização do Windows, com mapa
  (OpenStreetMap) e histórico de IP. Funciona também no ecrã de início de sessão, por exemplo, em caso de roubo. Armazenamento durante 30 dias.

- **39 idiomas**: todas as línguas oficiais da UE, outras línguas europeias (incluindo norueguês, islandês, ucraniano,
  turco, sérvio) bem como chinês (simplificado e tradicional/Taiwan), japonês e coreano. Cada
  progenitor escolhe o seu idioma no site. Por criança, pode-se definir o idioma no PC (ecrã de bloqueio,
  avisos). As palavras-chave dos alertas existem em cada idioma, e a oferta de ajuda indica os números de emergência do país.

**Para o operador do servidor (Super-Admin)**
- Criar famílias, convidar pais através de **link de convite** (válido por 7 dias, utilizável uma vez). Não há registo aberto.
- Bloquear contas, redefinir acesso (palavra-passe esquecida / telemóvel perdido), gerir famílias
- O administrador não vê **nenhum** dado das crianças. Cada família vê apenas os seus próprios filhos e dispositivos.

**No PC da criança**
- Um único instalador com runtime .NET integrado. Não requer pré-instalação (Windows 10/11, x64).
- Descarregar o programa do site, iniciar na conta de administrador e selecionar as contas das crianças. Pronto.
- Avisos 10 / 5 / 1 minuto antes do fim, tempo restante na barra de tarefas

## Estrutura

```
 Eltern (Browser) ──HTTPS + Login + 2FA──▶  PaCo-Server (ASP.NET Core, SQLite, Docker)
                                              │  signiert Regeln (ECDSA P-256)
 Kinder-PC                                    │
 ┌──────────────────────────────┐   HTTPS     │
 │ PaCo-Dienst (LocalSystem)    │◀───────────▶┘  Geräte-Token, alle 15–30 s
 │  • Zeit zählen & durchsetzen │
 │  • Regeln signiert gecacht   │  → funktioniert offline weiter
 │  • Browser-/App-Sperren      │
 ├──────────────────────────────┤
 │ Sitzungs-Agent (SYSTEM, in   │  Sperrbildschirm auf eigenem Desktop,
 │ der Kinder-Sitzung)          │  Ton aus, Warnungen, Programm-Statistik
 └──────────────────────────────┘
```

| Pasta | Conteúdo |
|---|---|
| `src/PaCo.Shared` | Núcleo comum: regras, lógica de tempo, assinaturas, códigos de desbloqueio |
| `src/PaCo.Server` | Servidor web, interface para pais, API de dispositivos |
| `src/PaCo.Client` | Windows: instalador, serviço, agente de sessão (um único `PaCo.exe`) |
| `tests/PaCo.Tests` | Testes unitários, de API e de ponta a ponta da interface web |
| `deploy/` | Dockerfile, docker-compose, configuração de exemplo |
| `docs/` | Guias e conceito de segurança |

## Documentação

- [Configurar o servidor](server-setup.md): Docker, certificado HTTPS, router, primeiro administrador
- [Configurar o PC das crianças](client-install.md): Guia para pais
- [Segurança](security.md): Proteção contra manipulação, limites, modelo de ameaças
- [Operação](operations.md): Registos, resolução de problemas, cópias de segurança, atualizações
- [Desenvolvimento](development.md): Compilação, testes, detalhes da arquitetura

## Início rápido (servidor)

**Sem conhecimentos técnicos:** Descompacta `PaCo-Server-Einfach.zip` do lançamento mais recente e executa `setup.cmd` (Windows com
Docker Desktop) ou `setup.sh` (Linux) – imagem pronta, DuckDNS, certificado e abertura de porta via UPnP são configurados
automaticamente ([Guia](easy-setup.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Depois, abre `https://<deine-adresse>:8790`, inicia sessão com a palavra-passe temporária apresentada, define uma palavra-passe
própria e configura a aplicação de autenticação.

## Privacidade

- Todos os dados estão no teu servidor (ficheiro SQLite na pasta de dados).
- São guardados tempos de utilização por programa, eventos e regras, **sem** capturas de ecrã e **sem**
  introduções de teclado.
- O repositório **não contém** credenciais, chaves ou dados de utilizador. Um hook pre-commit impede isso
  (ver [docs/development.md](development.md)).
