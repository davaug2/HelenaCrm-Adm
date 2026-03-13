# Gerenciar Issues e Comentários no Jira

Consulta e gerencia issues (cards) e comentários no Jira usando a API REST via `curl`.

## Ações disponíveis

O usuário pode solicitar qualquer uma das seguintes ações (pergunte se não ficar claro):

- **consultar**: Buscar uma issue pelo ID (ex: `PROJ-123`) ou listar issues via JQL
- **criar**: Criar uma nova issue em um projeto
- **atualizar**: Atualizar campos de uma issue existente (status, assignee, resumo, descrição, etc.)
- **comentar**: Adicionar um comentário a uma issue
- **ver comentários**: Listar comentários de uma issue

## Variáveis de ambiente necessárias

- `JIRA_BASE_URL` — URL base da instância Jira (obrigatório, ex: `https://meutime.atlassian.net`)
- `JIRA_USER_EMAIL` — Email do usuário Jira (obrigatório)
- `JIRA_API_TOKEN` — API Token do Jira (obrigatório)
- `JIRA_DEFAULT_PROJECT` — Chave do projeto padrão (opcional, ex: `PROJ`)

## Instruções

### 1. Validação

Verifique se as variáveis obrigatórias estão definidas:
```bash
echo "JIRA_BASE_URL=${JIRA_BASE_URL:+set} JIRA_USER_EMAIL=${JIRA_USER_EMAIL:+set} JIRA_API_TOKEN=${JIRA_API_TOKEN:+set}"
```
Se alguma não estiver definida, informe o usuário qual está faltando e NÃO prossiga.

### 2. Autenticação

Todas as chamadas usam Basic Auth. Monte o header assim:
```bash
AUTH_HEADER=$(printf '%s:%s' "$JIRA_USER_EMAIL" "$JIRA_API_TOKEN" | base64)
```

Use em todas as chamadas:
```
--header "Authorization: Basic $AUTH_HEADER"
```

### 3. Consultar uma issue por ID

```bash
curl -s -o /tmp/jira_response.json -w "%{http_code}" \
  --request GET \
  --url "$JIRA_BASE_URL/rest/api/3/issue/<ISSUE_KEY>" \
  --header "Authorization: Basic $AUTH_HEADER" \
  --header "Content-Type: application/json"
```

Ao exibir a issue, mostre de forma organizada:
- **Chave**: key
- **Resumo**: fields.summary
- **Status**: fields.status.name
- **Tipo**: fields.issuetype.name
- **Prioridade**: fields.priority.name
- **Assignee**: fields.assignee.displayName (ou "Não atribuída")
- **Reporter**: fields.reporter.displayName
- **Descrição**: fields.description (converta o formato ADF para texto legível)
- **Labels**: fields.labels
- **Criada em**: fields.created
- **Atualizada em**: fields.updated

### 4. Buscar issues via JQL

```bash
curl -s -o /tmp/jira_response.json -w "%{http_code}" \
  --request GET \
  --url "$JIRA_BASE_URL/rest/api/3/search?jql=<JQL_ENCODED>&maxResults=<LIMIT>&fields=key,summary,status,assignee,priority,issuetype" \
  --header "Authorization: Basic $AUTH_HEADER" \
  --header "Content-Type: application/json"
```

Exemplos de JQL úteis:
- Issues do projeto: `project = PROJ ORDER BY updated DESC`
- Atribuídas a alguém: `assignee = "nome@email.com" AND status != Done`
- Sprint atual: `project = PROJ AND sprint in openSprints()`
- Por status: `project = PROJ AND status = "In Progress"`

Encode a query JQL para URL (substituir espaços por `%20`, `=` por `%3D`, etc.) usando:
```bash
JQL_ENCODED=$(python3 -c "import urllib.parse; print(urllib.parse.quote('$JQL'))")
```

Apresente os resultados em formato de tabela ou lista organizada.

### 5. Criar uma issue

Pergunte ao usuário (se não informado):
- **project**: Chave do projeto (ou use `$JIRA_DEFAULT_PROJECT`)
- **summary**: Resumo/título da issue
- **description**: Descrição (opcional)
- **issuetype**: Tipo (Task, Bug, Story, Epic). Padrão: Task

```bash
curl -s -o /tmp/jira_response.json -w "%{http_code}" \
  --request POST \
  --url "$JIRA_BASE_URL/rest/api/3/issue" \
  --header "Authorization: Basic $AUTH_HEADER" \
  --header "Content-Type: application/json" \
  --data '{
    "fields": {
      "project": {"key": "<PROJECT_KEY>"},
      "summary": "<RESUMO>",
      "description": {
        "type": "doc",
        "version": 1,
        "content": [
          {
            "type": "paragraph",
            "content": [
              {
                "type": "text",
                "text": "<DESCRICAO>"
              }
            ]
          }
        ]
      },
      "issuetype": {"name": "<TIPO>"}
    }
  }'
```

Se HTTP `201`: Issue criada. Mostre a chave e o link: `$JIRA_BASE_URL/browse/<ISSUE_KEY>`.

### 6. Atualizar uma issue

```bash
curl -s -o /tmp/jira_response.json -w "%{http_code}" \
  --request PUT \
  --url "$JIRA_BASE_URL/rest/api/3/issue/<ISSUE_KEY>" \
  --header "Authorization: Basic $AUTH_HEADER" \
  --header "Content-Type: application/json" \
  --data '{
    "fields": {
      "<CAMPO>": "<VALOR>"
    }
  }'
```

HTTP `204`: Atualização bem-sucedida.

Para **transição de status** (mover entre colunas), primeiro liste as transições disponíveis:
```bash
curl -s -o /tmp/jira_transitions.json -w "%{http_code}" \
  --request GET \
  --url "$JIRA_BASE_URL/rest/api/3/issue/<ISSUE_KEY>/transitions" \
  --header "Authorization: Basic $AUTH_HEADER"
```

Depois execute a transição:
```bash
curl -s -o /tmp/jira_response.json -w "%{http_code}" \
  --request POST \
  --url "$JIRA_BASE_URL/rest/api/3/issue/<ISSUE_KEY>/transitions" \
  --header "Authorization: Basic $AUTH_HEADER" \
  --header "Content-Type: application/json" \
  --data '{"transition": {"id": "<TRANSITION_ID>"}}'
```

### 7. Adicionar comentário a uma issue

```bash
curl -s -o /tmp/jira_response.json -w "%{http_code}" \
  --request POST \
  --url "$JIRA_BASE_URL/rest/api/3/issue/<ISSUE_KEY>/comment" \
  --header "Authorization: Basic $AUTH_HEADER" \
  --header "Content-Type: application/json" \
  --data '{
    "body": {
      "type": "doc",
      "version": 1,
      "content": [
        {
          "type": "paragraph",
          "content": [
            {
              "type": "text",
              "text": "<COMENTARIO>"
            }
          ]
        }
      ]
    }
  }'
```

HTTP `201`: Comentário adicionado. Informe o usuário.

### 8. Listar comentários de uma issue

```bash
curl -s -o /tmp/jira_response.json -w "%{http_code}" \
  --request GET \
  --url "$JIRA_BASE_URL/rest/api/3/issue/<ISSUE_KEY>/comment?orderBy=-created&maxResults=10" \
  --header "Authorization: Basic $AUTH_HEADER" \
  --header "Content-Type: application/json"
```

Mostre cada comentário com:
- **Autor**: author.displayName
- **Data**: created (formatada)
- **Conteúdo**: body (converta ADF para texto legível)

### 9. Tratamento de erros

- HTTP `200`/`201`/`204`: Sucesso.
- HTTP `401`: Credenciais inválidas. Peça ao usuário para verificar `JIRA_USER_EMAIL` e `JIRA_API_TOKEN`.
- HTTP `403`: Sem permissão. Informe o usuário.
- HTTP `404`: Issue ou recurso não encontrado. Verifique a chave/URL.
- HTTP `400`: Dados inválidos. Leia o body da resposta e mostre os erros.
- Outros: Leia `/tmp/jira_response.json` e apresente detalhes.

### 10. Limpeza

Remova arquivos temporários após cada operação:
```bash
rm -f /tmp/jira_response.json /tmp/jira_transitions.json
```

## Exemplo de uso

```
/jira
```

Exemplos diretos:
```
/jira Consulte a issue PROJ-123
/jira Liste as issues abertas atribuídas a mim no projeto HELENA
/jira Crie uma task no projeto HELENA com título "Implementar login OAuth"
/jira Adicione um comentário na HELENA-45: "Correção aplicada no PR #12"
/jira Mova a HELENA-45 para Done
/jira Mostre os comentários da PROJ-100
```

## Segurança

- NUNCA exiba o `JIRA_API_TOKEN` no output.
- NUNCA faça log do token ou credenciais.
- Sempre use variáveis de ambiente por referência, nunca expanda os valores sensíveis.
- Escape caracteres especiais nos textos para evitar injeção no JSON.
