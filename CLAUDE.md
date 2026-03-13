# HelenaCrm-Adm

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
