# Send Email via SendGrid

Envia um email utilizando a API do SendGrid via `curl`.

## Parâmetros

O usuário deve fornecer os seguintes dados (pergunte o que não for informado):

- **to**: Endereço de email do destinatário
- **subject**: Assunto do email
- **body**: Corpo do email (pode ser texto simples ou HTML)
- **from** (opcional): Endereço de email do remetente. Se não informado, use a variável de ambiente `SENDGRID_FROM_EMAIL`.

## Variáveis de ambiente necessárias

- `SENDGRID_API_KEY` — Chave de API do SendGrid (obrigatória)
- `SENDGRID_FROM_EMAIL` — Email do remetente padrão (opcional, usado quando o "from" não é informado)

## Instruções

1. **Validação**: Antes de enviar, verifique se `SENDGRID_API_KEY` está definida executando:
   ```bash
   echo "${SENDGRID_API_KEY:+set}"
   ```
   Se não estiver definida, informe o usuário que ele precisa configurar a variável `SENDGRID_API_KEY` e NÃO prossiga.

2. **Determinar remetente**: Use o parâmetro `from` se fornecido, caso contrário use `$SENDGRID_FROM_EMAIL`. Se nenhum estiver disponível, pergunte ao usuário.

3. **Detectar tipo de conteúdo**: Se o body contiver tags HTML (`<`, `>`), use `type: "text/html"`. Caso contrário, use `type: "text/plain"`.

4. **Enviar o email** usando o seguinte comando `curl`:
   ```bash
   curl -s -o /tmp/sendgrid_response.json -w "%{http_code}" \
     --request POST \
     --url https://api.sendgrid.com/v3/mail/send \
     --header "Authorization: Bearer $SENDGRID_API_KEY" \
     --header "Content-Type: application/json" \
     --data '{
       "personalizations": [
         {
           "to": [{"email": "<DESTINATARIO>"}]
         }
       ],
       "from": {"email": "<REMETENTE>"},
       "subject": "<ASSUNTO>",
       "content": [
         {
           "type": "<TIPO_CONTEUDO>",
           "value": "<CORPO>"
         }
       ]
     }'
   ```

5. **Verificar resposta**:
   - HTTP `202`: Email enviado com sucesso. Informe o usuário.
   - HTTP `401`: Chave de API inválida. Peça ao usuário para verificar `SENDGRID_API_KEY`.
   - HTTP `400`: Erro nos dados. Leia o body da resposta em `/tmp/sendgrid_response.json` e mostre o erro ao usuário.
   - Outros códigos: Leia `/tmp/sendgrid_response.json` e apresente detalhes do erro.

6. **Limpeza**: Remova o arquivo temporário após a verificação:
   ```bash
   rm -f /tmp/sendgrid_response.json
   ```

## Exemplo de uso

O usuário pode invocar esta skill com:
```
/send-email
```

E então fornecer os dados, ou diretamente:
```
/send-email Envie um email para joao@exemplo.com com assunto "Reunião amanhã" e corpo "Olá João, confirmando nossa reunião amanhã às 14h."
```

## Segurança

- NUNCA exiba a `SENDGRID_API_KEY` no output.
- NUNCA faça log da chave de API.
- Sempre use a variável de ambiente por referência (`$SENDGRID_API_KEY`), nunca expanda o valor.
- Escape caracteres especiais no subject e body para evitar injeção no JSON.
