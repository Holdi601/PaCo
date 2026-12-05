<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# Configurar o servidor

O servidor PaCo executa-se como um contentor Docker num servidor doméstico/NAS com Linux. Ele próprio comunica via HTTPS, não sendo necessário
um proxy reverso.

> **É mais simples:** Para Windows (Docker Desktop) e Linux existe uma imagem pronta e um script de configuração que configura automaticamente o
> endereço DuckDNS, o certificado Let's Encrypt, a abertura de porta UPnP, as notificações push e o primeiro acesso:
> [deploy/easy](easy-setup.md) (como `PaCo-Server-Einfach.zip` em cada release). O guia aqui é o
> método manual, por exemplo, com um certificado próprio.

## Pré-requisitos

- Servidor Linux com Docker e Docker Compose
- Um endereço pelo qual o servidor seja acessível a partir da Internet, por exemplo, DynDNS como DuckDNS
- Um certificado TLS válido para esse endereço em ficheiros PEM (cadeia de certificados e chave privada), por exemplo, do
  Let's Encrypt via `acme.sh` com desafio DNS
- Uma porta TCP livre, encaminhada no router para o servidor (padrão: `8790`)

> Um certificado é válido para o **nome**, não para a porta. Se já tiveres um certificado para o teu domínio, por exemplo, para
> outro serviço, o PaCo pode utilizar os mesmos ficheiros apenas em modo de **leitura**.

## 1. Obter o código e configurar

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| Variável | Significado |
|---|---|
| `PACO_PUBLIC_URL` | Endereço pelo qual os PCs das crianças acedem ao servidor, por exemplo, `https://meinname.duckdns.org:8790` |
| `PACO_PORT` | Porta no host (encaminhamento do router para esta porta) |
| `PACO_TLS_DIR` | Pasta com os ficheiros PEM (montada apenas em modo de leitura) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | Nomes dos ficheiros da cadeia de certificados e da chave nesta pasta |
| `PACO_DATA_DIR` | Pasta de dados (base de dados, chaves de assinatura). **Fazer backup!** |
| `PACO_UID` / `PACO_GID` | Utilizador a quem pertence a pasta de dados e que pode ler os ficheiros TLS (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **Chave mestra** (`openssl rand -base64 32`). Encripta todos os segredos guardados (2FA, códigos de emergência, chaves familiares, chaves de assinatura). Está intencionalmente **fora** da pasta de dados – uma cópia da pasta de dados sozinha torna-se assim inútil. Guarda-a adicionalmente num gestor de palavras-passe. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. Iniciar

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

A compilação demora alguns minutos na primeira vez. Constrói o servidor **e** o instalador para Windows.

No primeiro arranque, o servidor gera a **chave de assinatura** `policy-signing-key.pem` na pasta de dados. Todos os PCs das crianças
confiam exatamente nesta chave. Se for perdida, todos os dispositivos terão de ser emparelhados novamente, por isso deve estar incluída no
backup (ver [Operação](operations.md)).

## Notificações push (ntfy)

A stack Compose inicia adicionalmente um servidor [ntfy](https://ntfy.sh) próprio (contentor `paco-ntfy`). Uma única vez:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

Os utilizadores anónimos só podem **ler**, o envio é feito apenas com o token do PaCo. Cada família recebe um tópico secreto e aleatório.
Os pais configuram a aplicação através de **Notificações no telemóvel** no website (instruções com código QR).

## Opcional: Vigilante na rede doméstica

Se os PCs das crianças estiverem (pelo menos por vezes) na **mesma rede que o servidor**, um pequeno contentor adicional
(`paco-lan-watch`) pode notificar quando um PC está ligado nessa rede, mas o PaCo permanece silencioso – por exemplo, porque foi desligado
ou porque foi iniciado outro sistema operativo. Os pais recebem então uma notificação push após 15 minutos
(pode ser desativada por dispositivo). Para PCs em outras redes, o vigilante não serve para nada – para isso existe o aviso após
alguns dias sem contacto.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

Como funciona: O vigilante consulta a cada minuto via ARP, quais os endereços de hardware (MAC) que respondem na rede – o ARP
é respondido por qualquer dispositivo ligado, mesmo atrás da firewall do Windows. Por isso, executa-se na rede do host com a única permissão `NET_RAW` e envia apenas a lista de endereços (com token) para o PaCo. O PaCo compara-os com os
endereços reportados pelos próprios PCs e não guarda nada sobre outros dispositivos. Antes da suspensão, o PC desliga-se brevemente,
para que uma placa de rede que continue a responder durante o sono não provoque um falso alarme. Com
`PaCo__LanSilentMinutes` podes alterar o tempo de espera.

## 3. Router

Encaminha as portas TCP `PACO_PORT` (website, padrão 8790) e `PACO_NTFY_PORT` (push, padrão 8792) para o servidor. Testa a partir do exterior, por exemplo, do telemóvel sem Wi-Fi:
`https://<endereço>:8790` deve mostrar a página de início de sessão, com um símbolo de cadeado válido.

## 4. Criar super-admin

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

A saída contém uma **palavra-passe provisória**. No primeiro login tens de:

1. definir uma palavra-passe própria (mínimo 12 caracteres) e
2. configurar uma aplicação de autenticação (Google Authenticator, Microsoft Authenticator, Aegis …) e anotar os códigos de emergência.

Perdeste o acesso? `admin-reset` repõe a palavra-passe e a 2FA:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. Convidar pais

**Administração → Convidar pais**: preenche o nome, e-mail e família (nova ou existente) e envia o link gerado,
por exemplo, via mensageiro. O link é válido por 7 dias e funciona apenas uma vez. Assim, os pais definem a sua palavra-passe
e configuram a 2FA.

## Atualizações

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

As alterações à base de dados são aplicadas automaticamente no arranque. Atualizas os PCs das crianças iniciando o novo
instalador no PC e escolhendo **Atualizar** (ver [PC das crianças](client-install.md)).
