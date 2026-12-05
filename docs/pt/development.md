<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Desenvolvimento

## Pré-requisitos

- .NET SDK 10 (ver `global.json`)
- Windows para o cliente. O servidor também funciona em Linux e macOS.

## Compilar e testar

```bash
dotnet build PaCo.slnx
dotnet test
```

Os testes incluem:

- **Núcleo**: Regras de tempo (quota, janelas de tempo, tempo extra, códigos), códigos de desbloqueio (manipulação, dia/criança incorretos),
  verificação de assinatura, bloqueio por força bruta
- **Servidor/API**: Vinculação (código único), atribuição de contas, sincronização com verificação de assinatura, rejeição de crianças alheias e
  tokens incorretos, **isolamento de inquilinos**
- **Interface web ponta a ponta**: Login do administrador com TOTP → convite → palavra-passe + 2FA → criar criança → regras →
  tempo extra, código de desbloqueio, bloqueio → todas as páginas. Inclui também o bloqueio da conta após tentativas falhadas.

Para o cliente Windows, existe adicionalmente um teste em VM (instalação, passagem do tempo, bloqueio, cancelamento de sessão), ver
`tests/e2e-vm/` (a seguir).

## Iniciar o servidor localmente

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

Os dados ficam em `src/PaCo.Server/paco-data/` (ignorado pelo git).

## Cliente

Um único `PaCo.exe` com várias funções:

| Chamada | Função |
|---|---|
| `PaCo.exe` | Assistente de instalação (duplo clique, solicita direitos de administrador) |
| `PaCo.exe --service` | Serviço do Windows (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Agente de sessão, iniciado pelo serviço como SYSTEM na sessão da criança |
| `PaCo.exe --uninstall` | Desinstalação |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | Instalação não assistida |

Publicar como ficheiro único autónomo (inclui o runtime .NET):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

A compilação Docker faz isto automaticamente e coloca o ficheiro como `PaCo-Setup.exe` na imagem do servidor. No download,
o servidor anexa o endereço do servidor e o código de vinculação ao ficheiro (`SetupPayload`).

## Traduções

O idioma de origem é o alemão. O texto em alemão serve simultaneamente de chave (como no gettext):

- Website: `@T("…")` / `@F("… {0}", x)` em Razor, `Ui.T` / `Ui.F` em C# → `src/PaCo.Server/I18n/server.{lang}.json`
- Cliente: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Textos comuns (eventos, verificação de segurança, categorias de alarme, oferta de ajuda): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Palavras-chave de alarme por idioma: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Tabelas de rótulos estão entre `// i18n-keys:start <katalog>` e `// i18n-keys:end`.

O cliente guarda eventos com modelo e argumentos (`LocText`), para que o website os mostre no idioma do
respectivo progenitor. As notificações push são enviadas no idioma escolhido pela maioria dos progenitores da família.

Após alterar ou adicionar textos:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` falha se um idioma não traduzir um texto, se os marcadores `{0}` divergirem ou se as listas de chaves
estiverem desatualizadas. Um novo idioma deve ser adicionado a `Languages.All` (`src/PaCo.Shared/I18n/Languages.cs`).

## Migrações da base de dados

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Segredos e Git

Após clonar, ative uma vez o guardião de segredos:

```bash
git config core.hooksPath .githooks
```

O hook `.githooks/pre-commit` bloqueia commits com:

- Bases de dados, chaves, certificados, ficheiros `.env`, ficheiros Exe
- Padrões típicos de segredos (chaves privadas, tokens GitHub/AWS, token DuckDNS, atribuições de palavras-passe)
- os **valores** de variáveis de ambiente cujos nomes constam em `.git/secret-envvars.txt` (por exemplo, palavras-passe do servidor)
- padrões pessoais de `.git/secret-patterns.txt` (domínio próprio, nome, IP doméstico …)

Ambos os ficheiros `.git/…` existem apenas localmente e nunca são enviados para o commit.
