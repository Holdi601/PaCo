<!-- translated from docs/client-install.md @ d55f7127b9f42848 – edit the German source, not this file -->

# Kinder-PC einrichten (Anleitung für Eltern)

Duração: aprox. 5 minutos. Precisas do PC da criança e da **conta de administrador** nesse PC.

## Verificar antes

- **A criança tem uma conta Windows própria**, que **não é administrador**. No instalador, podes converter
  uma conta de criança de administrador numa conta padrão com um visto.
- Conheces a palavra-passe de uma **conta de administrador** no PC (por exemplo, a tua própria conta). A criança não deve conhecê-la.
- Recomendado: nas definições do Windows, remove as restrições da Microsoft Family para a criança, para que os
  dois sistemas não entrem em conflito.

## Instalação

1. Iniciar sessão no PC da criança com a **conta de administrador**, não com a conta da criança.
2. Abrir o site do PaCo → **Dispositivos** → **Transferir instalador**.
   O ficheiro já contém o endereço do servidor e um código de associação único (válido durante 24 horas).
3. Executar `PaCo-Setup.exe` e responder **Sim** à pergunta do Windows «Permitir alterações?».
   Se aparecer a mensagem «O computador foi protegido pelo Windows»: **Mais informações → Executar mesmo assim**.
4. Clicar em **Ligar**.
5. Para cada conta do Windows, selecionar a que criança pertence ou «nenhuma criança» para adultos.
6. **Verificação de segurança**: o PaCo verifica se a conta da criança é uma conta padrão, se as contas de administrador têm palavra-passe,
   se a proteção antivírus, a firewall e o SmartScreen estão ativos, etc. Com a opção «Aplicar automaticamente correções recomendadas»
   assinalada, o PaCo resolve o que consegue resolver sozinho. **Resolve tu mesmo os pontos vermelhos sem resolução automática**, especialmente
   definir uma palavra-passe para cada conta de administrador.
7. **Instalar**. Concluído.

Depois, na página web, configura a aplicação ntfy em **Notificações do telemóvel**, para que os alertas cheguem imediatamente ao teu telemóvel.

As regras aplicam-se imediatamente a todas as crianças com sessão iniciada e, na próxima sessão de início, a todas as outras.

## O que a criança vê

- Um ícone de um sinal na área de notificação, no canto inferior direito. Ao passar o rato por cima, mostra o tempo restante.
- Avisos 10, 5 e 1 minuto antes do término.
- No final do tempo, conforme a configuração:
  - **Ecrã de bloqueio**: O som desliga-se e aparece um ecrã preto. Só se pode continuar com um
    código de desbloqueio dos pais ou com tempo extra através do site. A criança também pode fazer logout ali.
  - **Logout**: O som desliga-se e a criança é desconectada. Se voltar a iniciar sessão, tem 60 segundos para
    introduzir um código de desbloqueio.

## Código de desbloqueio

No site da criança: **Código de desbloqueio → Escolher duração → Gerar**. O código de 10 dígitos é dito à criança,
por exemplo, por telefone. É válido apenas para hoje, apenas para esta criança e apenas uma vez, e funciona **mesmo sem Internet** no
PC. Após 5 tentativas incorretas, a entrada fica bloqueada durante alguns minutos.

## Atualizar / Remover

- **Atualizar**: Inicie o novo instalador na conta de administrador e selecione **Atualizar**. Todas as
  configurações serão mantidas.
- **Remover**: Primeiro, no site, selecione **Dispositivos → Remover dispositivo**. Em seguida, no PC, na conta de administrador, remova em
  *Configurações → Apps → PaCo Controlo Parental → Desinstalar*.

## Dicas para mais segurança

- Definir uma **palavra-passe de BIOS/UEFI** e desativar o arranque a partir de USB. Caso contrário, uma criança com conhecimentos técnicos pode alterar
  a hora no BIOS ou iniciar outro sistema.
- Nenhuma criança conhece a palavra-passe da conta de administrador.
- No site, em **Regras → Internet**, ativar a opção «Bloquear outros navegadores».
