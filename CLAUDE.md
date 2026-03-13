# HelenaCrm-Adm

## Configuração do Discord Bot

Para usar a skill `/discord-dm`, configure as seguintes variáveis de ambiente:

```bash
export DISCORD_BOT_TOKEN="token-do-seu-bot-aqui"
export DISCORD_TEAM="joao:123456789012345678,maria:987654321098765432"  # opcional
```

### Como obter o token do Bot

1. Acesse o [Discord Developer Portal](https://discord.com/developers/applications)
2. Crie uma nova Application (ou selecione uma existente)
3. Vá em **Bot** no menu lateral
4. Clique em "Reset Token" para gerar um novo token e copie-o
5. Em **Privileged Gateway Intents**, habilite **Message Content Intent**
6. Para adicionar o bot ao seu servidor, vá em **OAuth2 > URL Generator**, selecione o scope `bot` e a permissão `Send Messages`, e use a URL gerada

### Como obter o User ID de um membro

1. No Discord, ative o **Modo Desenvolvedor** (Configurações > Avançado > Modo Desenvolvedor)
2. Clique com botão direito no nome do usuário e selecione "Copiar ID de Usuário"
3. Adicione o mapeamento na variável `DISCORD_TEAM`

---

## Configuração do Jira

Para usar a skill `/jira`, configure as seguintes variáveis de ambiente:

```bash
export JIRA_BASE_URL="https://meutime.atlassian.net"
export JIRA_USER_EMAIL="seu-email@empresa.com"
export JIRA_API_TOKEN="seu-api-token-aqui"
export JIRA_DEFAULT_PROJECT="PROJ"  # opcional
```

### Como obter o API Token

1. Acesse [Atlassian API Tokens](https://id.atlassian.com/manage-profile/security/api-tokens)
2. Clique em "Create API token"
3. Dê um nome descritivo (ex: "Claude Code") e clique em "Create"
4. Copie o token gerado e configure na variável `JIRA_API_TOKEN`

---

## Configuração do SendGrid

Para usar a skill `/send-email`, configure as seguintes variáveis de ambiente:

```bash
export SENDGRID_API_KEY="sua-chave-api-aqui"
export SENDGRID_FROM_EMAIL="remetente@seudominio.com"  # opcional
```

### Como obter a chave de API

1. Acesse [SendGrid API Keys](https://app.sendgrid.com/settings/api_keys)
2. Clique em "Create API Key"
3. Selecione "Restricted Access" e habilite apenas "Mail Send"
4. Copie a chave gerada e configure na variável `SENDGRID_API_KEY`

### Skills disponíveis

- `/send-email` — Envia um email via SendGrid
- `/discord-dm` — Envia uma mensagem direta no Discord para um membro do time
- `/jira` — Consulta, cria, atualiza issues e comentários no Jira
