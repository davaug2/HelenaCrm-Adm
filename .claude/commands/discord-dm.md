# Enviar Mensagem Direta no Discord

Envia uma mensagem direta (DM) para um membro do time via Bot do Discord usando `curl`.

## Parâmetros

O usuário deve fornecer os seguintes dados (pergunte o que não for informado):

- **user**: Nome/apelido do membro do time OU o User ID do Discord (numérico)
- **message**: Conteúdo da mensagem a ser enviada

## Variáveis de ambiente necessárias

- `DISCORD_BOT_TOKEN` — Token do Bot do Discord (obrigatório)
- `DISCORD_TEAM` — Mapeamento de nomes para User IDs do Discord (opcional, formato: `nome1:id1,nome2:id2`)

Exemplo de `DISCORD_TEAM`:
```bash
export DISCORD_TEAM="joao:123456789012345678,maria:987654321098765432,pedro:111222333444555666"
```

## Instruções

1. **Validação**: Verifique se `DISCORD_BOT_TOKEN` está definida:
   ```bash
   echo "${DISCORD_BOT_TOKEN:+set}"
   ```
   Se não estiver definida, informe o usuário que ele precisa configurar a variável `DISCORD_BOT_TOKEN` e NÃO prossiga.

2. **Resolver User ID**:
   - Se o usuário forneceu um ID numérico (somente dígitos), use-o diretamente.
   - Se forneceu um nome/apelido, procure na variável `DISCORD_TEAM` pelo mapeamento correspondente. Faça a busca case-insensitive.
   - Se `DISCORD_TEAM` não estiver definida ou o nome não for encontrado, liste os membros disponíveis (se houver) e peça ao usuário para fornecer o User ID diretamente.

3. **Abrir canal DM** com o usuário do Discord:
   ```bash
   curl -s -o /tmp/discord_dm_channel.json -w "%{http_code}" \
     --request POST \
     --url https://discord.com/api/v10/users/@me/channels \
     --header "Authorization: Bot $DISCORD_BOT_TOKEN" \
     --header "Content-Type: application/json" \
     --data '{"recipient_id": "<USER_ID>"}'
   ```
   - HTTP `200`: Extraia o `id` do canal da resposta JSON.
   - Outros códigos: Leia `/tmp/discord_dm_channel.json` e mostre o erro ao usuário.

4. **Enviar a mensagem** no canal DM criado:
   ```bash
   curl -s -o /tmp/discord_dm_response.json -w "%{http_code}" \
     --request POST \
     --url "https://discord.com/api/v10/channels/<CHANNEL_ID>/messages" \
     --header "Authorization: Bot $DISCORD_BOT_TOKEN" \
     --header "Content-Type: application/json" \
     --data '{"content": "<MENSAGEM>"}'
   ```

5. **Verificar resposta**:
   - HTTP `200`: Mensagem enviada com sucesso. Informe o usuário com o nome do destinatário.
   - HTTP `401`: Token do bot inválido. Peça ao usuário para verificar `DISCORD_BOT_TOKEN`.
   - HTTP `403`: O bot não tem permissão para enviar DM a este usuário (o usuário pode ter DMs desabilitadas ou não compartilha um servidor com o bot).
   - HTTP `429`: Rate limit atingido. Leia o campo `retry_after` da resposta e informe ao usuário.
   - Outros códigos: Leia `/tmp/discord_dm_response.json` e apresente detalhes do erro.

6. **Limpeza**: Remova os arquivos temporários:
   ```bash
   rm -f /tmp/discord_dm_channel.json /tmp/discord_dm_response.json
   ```

## Exemplo de uso

O usuário pode invocar esta skill com:
```
/discord-dm
```

E então fornecer os dados, ou diretamente:
```
/discord-dm Mande uma mensagem pro João dizendo "Deploy finalizado com sucesso! Pode testar o ambiente de staging."
```

Ou usando User ID diretamente:
```
/discord-dm Envie para 123456789012345678 a mensagem "Build passou, PR pronto pra review."
```

## Segurança

- NUNCA exiba o `DISCORD_BOT_TOKEN` no output.
- NUNCA faça log do token do bot.
- Sempre use a variável de ambiente por referência (`$DISCORD_BOT_TOKEN`), nunca expanda o valor.
- Escape caracteres especiais na mensagem para evitar injeção no JSON (aspas duplas, barras invertidas, newlines).
