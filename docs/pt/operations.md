<!-- translated from docs/operations.md @ 9dff23a287b2e854 – edit the German source, not this file -->

# Operação, resolução de problemas, backup

## Registos

**Servidor**

```bash
docker logs --tail 200 -f paco
```

São registados inícios de sessão (incluindo falhas, com IP), bloqueios de contas, convites, associações e erros.
Os registos rodam automaticamente (5 × 10 MB).

**PC das crianças**

`C:\ProgramData\PaCo\paco.log` (legível apenas como administrador, roda aos 2 MB). Contém, entre outros:

- Início do serviço e versão, sessões de crianças detetadas, início e ligação do agente
- Cada bloqueio, desbloqueio, término de sessão e aviso com motivo
- Erros de sincronização (servidor inacessível …)
- Regras assumidas ou rejeitadas

Eventos importantes (bloqueado, terminou sessão, código errado, relógio alterado, erro do agente) são também enviados ao servidor.
Aparecem no site em **Estatísticas** da criança e como aviso na **Visão geral**.

**No site:**

- **Dispositivos → 📋 Registo** (pais): todos os eventos do PC, filtráveis por *tentativas de evasão possíveis*
  (relógio alterado, código errado, programa bloqueado iniciado, modo de segurança, utilização sem Internet,
  programa da sessão terminado …) e *erros técnicos*. Com **„Obter registo de diagnóstico“**, o PC envia os últimos
  registos do seu `paco.log` (guardados cifrados, mantêm-se os últimos 3).
- **Gestão → 🩺 Estado dos dispositivos** (super-admin): versão, último contacto e erros técnicos de todos os dispositivos, sem
  dados das crianças.

Erros do cliente são enviados automaticamente ao servidor, no máximo 20 por hora e dispositivo.

Estado do serviço no PC (PowerShell como administrador):

```powershell
Get-Service PaCo
Get-Content C:\ProgramData\PaCo\paco.log -Tail 50
```

## Problemas frequentes

| Problema | Causa / Solução |
|---|---|
| Dispositivo „offline“ no site | PC desligado ou sem Internet. Procura no registo por „Falha na sincronização“. As regras continuam a aplicar-se. |
| „+15 Min“ não funciona | O PC está offline. Em vez disso, dá à criança um **código de desbloqueio**. |
| A criança não é monitorizada | Site → Dispositivos: A conta do Windows está associada à criança? |
| Aviso „direitos de administrador“ | Converte a conta da criança numa conta padrão (Definições → Contas → Família e outros utilizadores). |
| Código de associação inválido | É válido por 24 h e utilizável apenas uma vez. Descarrega um novo instalador no site. |
| Aviso do SmartScreen durante a instalação | O programa não está assinado: *Mais informações → Executar mesmo assim*. |

## Atualizações do cliente

1. **Publicar nova versão** (desenvolvedor): aumenta `<Versão>` em `Directory.Build.props`, faz commit,
   cria tag e envia (`git tag v1.2.0 && git push --tags`). O GitHub Actions testa, compila `PaCo-Setup.exe` e
   publica-a junto com a soma de verificação SHA-256 como release.
   Depois, no PC do desenvolvedor **assina**: `dotnet run tools/release/sign.cs -- release 1.2.0`. A chave privada
   está apenas lá (cifrada para o utilizador Windows); o servidor aceita apenas releases assinadas –
   uma conta GitHub comprometida sozinha não consegue instalar software nos PCs das crianças.
2. **Obter no servidor** (super-admin): *Gestão → Procurar atualizações no GitHub*. O servidor descarrega a
   release, verifica a soma de verificação e disponibiliza a versão imediatamente, também para novas instalações.
3. **Distribuir**: *Gestão → Atualizar todos os dispositivos* ou por dispositivo pelos pais em
   *Dispositivos → Instalar atualização*.

Segurança: Os PCs das crianças descarregam atualizações **apenas do teu servidor**. Cada atualização vem com um manifesto
(versão, SHA-256, tamanho), assinado pelo servidor com a sua chave de assinatura. O PC verifica a assinatura e a soma de verificação,
substitui o programa atomicamente e reinicia o serviço. Se a nova versão não iniciar, é restaurada automaticamente a
anterior.

## Backup

`deploy/backup/backup.sh` faz backup todas as noites da **instalação completa** cifrada para uma partilha SMB
(por exemplo, um segundo NAS): o diretório PaCo incl. `deploy/.env` (todas as credenciais e a chave mestra), o
pasta de dados (base de dados – copiada consistentemente durante a operação –, chaveiro, chave de assinatura cifrada,
capturas de ecrã) e os dados do ntfy.

- Cifragem: AES-256 (GPG, simétrico) com a **chave de backup** `~/.paco-backup-key`. Esta chave
  **nunca** é copiada para a partilha. **Guarda-a no gestor de palavras-passe** – sem ela não se consegue restaurar nenhum backup.
  Mesmo uma partilha aberta de convidado só lê dados ilegíveis.
- Definições em `~/.paco-backup.conf`, por exemplo, `SMB_SHARE=//nas2/backup`, `SMB_DIR=PaCo-Backup`, `KEEP_DAYS=14`.
- A transferência SMB corre num pequeno Docker image (`deploy/backup/Dockerfile`), no host não é instalado nada.
- Agendamento via `crontab -e`: `30 3 * * * /home/<user>/paco/deploy/backup/backup.sh >> /home/<user>/paco-backup.log 2>&1`

## Restaurar

```bash
# Backup-Datei von der Freigabe holen, dann:
gpg --batch --pinentry-mode loopback --passphrase-file ~/.paco-backup-key -d paco-2026-11-22_0330.tar.gz.gpg | tar -xzf -
# Ergebnis: paco/ (Code + deploy/.env), paco-data/, paco-ntfy/ – an ihren Platz legen, dann:
cd paco && docker compose -f deploy/docker-compose.yml up -d --build
```
