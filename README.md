# Video Downloader Service

Serviço genérico para download de vídeos de múltiplas fontes (YouTube, Vimeo, Twitter, Instagram, TikTok, etc.) com armazenamento no AWS S3.

## Arquitetura

```
┌─────────────┐     ┌───────────┐     ┌──────────────┐     ┌─────┐
│   API REST  │────▶│   Redis   │◀────│    Worker    │────▶│  S3 │
│  (ASP.NET)  │     │  (Queue)  │     │ (Background) │     │     │
└─────────────┘     └───────────┘     └──────────────┘     └─────┘
                                            │
                                        ┌───┴───┐
                                        │yt-dlp │
                                        └───────┘
```

- **API**: Recebe requisições de download, enfileira no Redis, retorna status
- **Worker**: Consome a fila, faz download via yt-dlp, faz upload para S3
- **Redis**: Fila de mensagens e armazenamento de status
- **S3**: Armazenamento final dos vídeos

## Projetos

| Projeto | Descrição |
|---------|-----------|
| `VideoDownloader.Core` | Models, interfaces, enums |
| `VideoDownloader.Infrastructure` | S3, Redis, yt-dlp implementations |
| `VideoDownloader.Api` | REST API (ASP.NET Core) |
| `VideoDownloader.Worker` | Background service consumer |

## Executar com Docker Compose

```bash
docker-compose up --build
```

Isso levanta: API (porta 8080), Redis (porta 6379), LocalStack/S3 (porta 4566).

## API Endpoints

```
POST   /api/downloads              # Solicitar download de um vídeo
GET    /api/downloads              # Listar todos os downloads
GET    /api/downloads/{id}         # Status de um download específico
GET    /api/downloads/{id}/presigned-url  # URL temporária para baixar do S3
```

### Exemplo de uso

```bash
# Solicitar download
curl -X POST http://localhost:8080/api/downloads \
  -H "Content-Type: application/json" \
  -d '{"url": "https://youtu.be/9ZSZyQrlTxI"}'

# Verificar status
curl http://localhost:8080/api/downloads/{id}

# Obter link de download
curl http://localhost:8080/api/downloads/{id}/presigned-url
```

## Fontes suportadas

O yt-dlp suporta milhares de sites. As fontes são detectadas automaticamente:
- YouTube
- Vimeo
- Twitter/X
- Instagram
- TikTok
- Qualquer outro site suportado pelo yt-dlp

## Configuração

Variáveis de ambiente ou `appsettings.json`:

| Variável | Descrição | Default |
|----------|-----------|---------|
| `Redis__ConnectionString` | Conexão Redis | `localhost:6379` |
| `S3__BucketName` | Nome do bucket S3 | `video-downloads` |
| `S3__Region` | Região AWS | `us-east-1` |
| `S3__ServiceUrl` | URL do S3 (para LocalStack) | `http://localhost:4566` |
| `S3__AccessKey` | AWS Access Key | `test` |
| `S3__SecretKey` | AWS Secret Key | `test` |
| `Download__Quality` | Qualidade do vídeo | `best` |
| `Download__OutputFormat` | Formato de saída | `mp4` |
