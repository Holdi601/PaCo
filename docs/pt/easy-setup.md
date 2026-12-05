<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# Servidor PaCo – configuração simples

Para pais sem conhecimentos técnicos: o servidor funciona num PC ou num pequeno servidor doméstico que deve estar sempre ligado, se possível
(PC com Windows, computador Linux, Raspberry Pi 4/5, NAS com Docker). Um script pergunta tudo o que é necessário. O endereço, o certificado,
a abertura de portas e as notificações push são configurados automaticamente.

## O que precisas

- **Docker**: no Windows [Docker Desktop](https://www.docker.com/products/docker-desktop/), no Linux Docker com Compose
- **Uma conta gratuita DuckDNS**: [duckdns.org](https://www.duckdns.org), registo, por exemplo, com Google ou GitHub.
  Cria lá um nome, por exemplo `familie-mueller-paco`, e copia o **Token**.
  - **Já tens DuckDNS para o Home Assistant?** Então usa o mesmo Token e cria simplesmente um *segundo* nome para
    o PaCo (até 5 nomes são gratuitos). O Home Assistant continua a funcionar sem alterações.
- **Um router com UPnP**, ou abres duas portas manualmente (ver abaixo).

## Configuração

1. Guarda esta pasta num local permanente, por exemplo `C:\PaCo-Server` ou `~/paco-server`.
2. Inicia:
   - **Windows**: duplo clique em **`setup.cmd`**
   - **Linux**: `sh setup.sh`
3. Introduz o nome DuckDNS, o Token e o teu endereço de e-mail. Após 2–5 minutos, o script mostra o endereço da página do PaCo
   e a tua palavra-passe provisória.
4. **Importante:** Copia o conteúdo do ficheiro `.env` para o teu gestor de palavras-passe. Contém a chave principal.

Depois inicias sessão na página do PaCo, crias os perfis das crianças e instalas o PaCo nos PC delas.

## Router

O script abre as portas **8790** (PaCo) e **8792** (Push) via UPnP. Se não funcionar:

- **FRITZ!Box**: ativa *Rede doméstica → Rede → Definições de rede →* “Transmitir informações de estado via UPnP”,
  e em *Internet → Partilhas →* define no PC do servidor “Permitir partilhas de porta autónomas para este dispositivo”.
  Ou cria manualmente duas partilhas de porta (TCP 8790 e 8792) para este PC nesse local.
- **Outros routers**: procura no manual por “UPnP” ou “Encaminhamento de portas”.
- Se o script indicar **“nenhum IPv4 público próprio”** (DS-Lite/CGNAT, por exemplo, em algumas ligações por cabo e fibra),
  o servidor não pode ser alcançado a partir do exterior. Solicita um endereço IPv4 público ao fornecedor; muitas vezes é gratuito.

## Bom saber

- **Atualizações**: inicia novamente `setup.cmd` ou `setup.sh`. A nova imagem é descarregada, as definições mantêm-se.
- **O PC do servidor deve permanecer ligado.** Se estiver desligado, nos PC das crianças aplicam-se as últimas regras conhecidas.
  As alterações e notificações só chegam quando ele voltar a funcionar. No Windows, desativa o modo de suspensão no plano de energia.
  O Docker Desktop inicia automaticamente após o início de sessão no Windows.
- **Os dados** estão em volumes do Docker (`paco-server_paco-data` etc.), não nesta pasta. Elimina apenas com `docker compose down -v`.
- **Problemas**: `docker compose logs duckdns` mostra o endereço e o certificado, `docker compose logs paco` mostra o servidor.
